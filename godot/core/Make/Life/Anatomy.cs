using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>What lies under the skin and shows through it, the same rules for every animal: muscles from its joints, ribs from its trunk, sockets, lids, brow and cheeks from its eyes, toes from its feet. The card says only how much of each ("skin: one | muscle 1 | ribs 0.5 | brow 1 | cheek 1 | toes 4 | claw 1 ...").</summary>
public static class Anatomy
{
    /// <param name="head">the outline of the head, for the cheeks and the furrow of the brow</param>
    public static void Clothe(Body o, Fields f, Flesh head, int headOn, string stuff)
    {
        var b = o.Beast; var t = b.Thing; var p = new Pelt(t); if (!p.Take(b, stuff, f.Number("soft", 0.55f))) return; float muscle = f.Number("muscle", 1); Trunk(p, o, f); foreach (var l in b.Legs) if (l.Sprawl) continue; else Leg(p, o, l, muscle, f); if (head != null) Face(p, o, f, head, headOn); t.Pelt = p;
    }
    static Flesh Of(Thing t, int part, out Flesh.Cut cut) { cut = t.Parts[part].Shape as Flesh.Cut; return cut?.Of; }
    static void Leg(Pelt p, Body o, Leg l, float m, Fields card)
    {
        var t = o.B.Thing; int thigh = l.Bones[0], shin = l.Bones[1], shank = l.Bones[2], foot = l.Bones[3]; var f = Of(t, thigh, out var c0); Of(t, shin, out var c1); Of(t, shank, out var c2); Of(t, foot, out var c3); if (f == null || c3 == null) return; V S = l.At[0], K = l.At[1], A = l.At[2], F = l.At[3]; V side = new(l.Side, 0, 0), ahead = V.Ahead;
        float Deep(int k) => 0.5f * (f.Rings[k].A - f.Rings[k].B).Length; float R0 = 0; for (int k = c0.From + 1; k < c0.To; k++) R0 = MathF.Max(R0, Deep(k)); if (R0 == 0) R0 = Deep(c0.To); float R1 = Deep(c1.From), R2 = Deep(c2.From), W0 = 0, W1 = f.Rings[c1.From].Wide, W2 = f.Rings[c2.From].Wide; for (int k = c0.From + 1; k <= c0.To; k++) W0 = MathF.Max(W0, f.Rings[k].Wide); V M(V a, V b, float k) => V.Mix(a, b, k); bool fore = l.Pair > 0 || o.Beast.Pairs < 2;
        if (m > 0 && fore)
        {
            p.Group(0.7f * W0); p.Capsule(Under(o, S + new V(-l.Side * 0.35f * W0, 0.30f * R0, -0.30f * R0), 0.85f * W0), M(S, K, 0.38f) + side * (0.14f * m * W0) + ahead * (0.12f * R0), 0.70f * W0, 0.82f * W0, thigh);   // the blade of the shoulder and what covers it
            p.Group(0.5f * W0); p.Capsule(M(S, K, 0.25f) - ahead * (0.5f * R0) + side * (0.08f * W0), M(S, K, 0.92f) - ahead * (0.45f * R1), 0.62f * W0, 0.55f * W1, thigh);   // the triceps
            p.Group(0.5f * W1); p.Capsule(K - ahead * (0.72f * R1), K - ahead * (0.8f * R1) + V.Up * (0.25f * R1), 0.45f * W1, 0.35f * W1, shin);   // the point of the elbow
            p.Group(0.5f * W1); p.Capsule(M(K, A, 0.06f) + ahead * (0.22f * R1) + side * (0.12f * W1), M(K, A, 0.55f) + ahead * (0.12f * R2), 0.86f * W1, 0.7f * W2, shin);
            p.Cut(M(S, K, 0.2f) + side * (1.22f * W0) - ahead * (0.12f * R0), M(S, K, 0.95f) + side * (1.12f * W1) - ahead * (0.05f * R1), 0.16f * m * W0, 0.08f * m * W1, 0.45f * W0);
        }
        else if (m > 0)
        {
            p.Group(0.8f * W0); p.Capsule(Under(o, S + new V(-l.Side * 0.35f * W0, 0.42f * R0, -0.30f * R0), 1.05f * W0), M(S, K, 0.45f) - ahead * (0.38f * R0) + side * (0.14f * m * W0), 0.80f * W0, 0.78f * W0, thigh);   // rump and the back of the thigh
            p.Group(0.6f * W0); p.Capsule(S + ahead * (0.42f * R0) + side * (0.08f * W0), K + ahead * (0.12f * R1), 0.80f * W0, 0.82f * W1, thigh);   // its front, down to the knee
            p.Group(0.5f * W1); p.Capsule(M(K, A, 0.05f) - ahead * (0.45f * R1), M(K, A, 0.55f) - ahead * (0.25f * R1), 0.82f * W1, 0.5f * W2, shin);   // the calf
            p.Group(0.4f * W2); p.Capsule(M(K, A, 0.5f) - ahead * (0.5f * R1), A - ahead * (0.72f * R2), 0.28f * W2, 0.42f * W2, shin); p.Capsule(A - ahead * (0.62f * R2), A - ahead * (0.45f * R2) - V.Up * (0.6f * R2), 0.5f * W2, 0.4f * W2, shank);   // the sinew and the heel it pulls
            p.Cut(M(S, K, 0.15f) + side * (1.2f * W0), M(S, K, 1.05f) + side * (1.15f * W1) - ahead * (0.25f * R1), 0.14f * m * W0, 0.08f * m * W1, 0.45f * W0); p.Cut(M(K, A, 0.55f) - ahead * (0.02f * R1) + side * (1.05f * W2), M(K, A, 0.95f) - ahead * (0.12f * R2) + side * (1.05f * W2), 0.12f * W2, 0.12f * W2, 0.3f * W2);
        }
        int toes = (int)card.Number("toes", 0); if (toes > 0)
        {
            Ring low = f.Rings[c3.To]; float front = MathF.Max(low.A.Z, low.B.Z), rear = MathF.Min(low.A.Z, low.B.Z), len = front - rear, w = 0, x0 = low.Middle.X, y0 = low.Middle.Y; for (int k = c3.From; k <= c3.To; k++) w = MathF.Max(w, f.Rings[k].Wide); float top = 0; for (int k = c3.From; k <= c3.To; k++) if (MathF.Max(f.Rings[k].A.Z, f.Rings[k].B.Z) > rear + 0.7f * len) top = MathF.Max(top, f.Rings[k].Middle.Y - y0); top = Math.Clamp(top, 0.25f * len, 0.5f * len); float r = 1.18f * w / toes; p.Near(new V(x0, y0 + 0.3f * top, front - 0.3f * len), 1.1f * len, card.Number("toe fine", 1.5f));
            for (int i = 0; i < toes; i++)
            {
                float u = toes < 2 ? 0 : i / (toes - 1f) * 2 - 1, x = x0 + u * (w * 1.06f - 0.75f * r), tip = front + 0.05f * len - 0.17f * len * u * u; V root = new(x0 + (x - x0) * 0.6f, y0 + 0.8f * top, rear + 0.35f * len), knuckle = new(x, y0 + 0.95f * r + 0.18f * top, tip - 1.15f * r), end = new(x, y0 + 0.72f * r, tip - 0.62f * r); p.Group(0.35f * r); p.Capsule(root, knuckle, 0.85f * r, 0.94f * r, foot); p.Capsule(knuckle, end, 0.94f * r, 0.74f * r, foot);
                if (card.Number("claw", 1) is > 0 and var claw) { V a = end + new V(0, 0.18f * r, 0.45f * r), e = end + new V(0, -0.3f * r, (0.75f + 0.55f * claw) * r); p.Group(0.05f * r); p.Capsule(a, e, 0.24f * r, 0.08f * r, foot); p.Paint(a + new V(0, 0, 0.32f * r), e, 0.30f * r, 0.3f * r, 0x1d1814); }
            }
        }
    }
    /// <summary>A muscle at the hip or the shoulder lies under the line of the back, however thick the leg is: so deep that a ball of r round it does not stand out.</summary>
    static V Under(Body o, V at, float r)
    {
        float top = -1e9f; foreach (var q in o.B.Thing.Parts) if (q.Shape is Flesh.Cut { Of: var f } && f.Rings.Length > 5 && (o.Beast.Roles[o.B.Thing.Parts.IndexOf(q)] & Role.Carries) != 0) for (int i = 0; i + 1 < f.Rings.Length; i++) { V a = f.Rings[i].A, b = f.Rings[i + 1].A; float lo = MathF.Min(a.Z, b.Z), hi = MathF.Max(a.Z, b.Z); if (at.Z < lo || at.Z > hi || hi - lo < 1e-6f) continue; top = MathF.Max(top, a.Y + (b.Y - a.Y) * (at.Z - a.Z) / (b.Z - a.Z)); }
        return top < -1e8f ? at : at with { Y = MathF.Min(at.Y, top - r) };
    }
    /// <summary>The face of a monkey or an ape: one brow over both eyes, bare skin round eyes and mouth, two nostrils without a snout, wide lips.</summary>
    static void Ape(Pelt p, Body o, Fields card, Flesh head, int on)
    {
        var (E0, _, R) = o.Looks[0]; var (E1, _, _) = o.Looks[1]; V mid = (E0 + E1) * 0.5f; float half = MathF.Abs(E0.X - mid.X), big = card.Number("ape", 1), brow = card.Number("brow", 1); int last = head.Rings.Length - 1; Ring front = head.Rings[last - 1]; float wide = 1.05f * front.Wide * big, zEnd = head.Rings[last].Middle.Z, yTop = front.A.Y, yLow = front.B.Y, tall = yTop - yLow; uint bare = card.Colour("mask", 0xc09070), dark = Coat.Shade(bare, 0.32f), lip = Coat.Shade(bare, 0.74f);
        /* the place on the face before (x, y), found from in front */ V On(float x, float y) { float a = mid.Z - 2 * half, z = zEnd + 3 * R; for (int i = 0; i < 11; i++) { float m = 0.5f * (a + z); if (p.Deep(new V(x, y, m)) < 0) a = m; else z = m; } return new V(x, y, a); }
        // the brow: one bar that bends back at its ends
        if (brow > 0) { p.Group(0.9f * R); float r0 = 0.52f * brow * R; V B(float u) => mid + new V(u * half, (1.42f - 0.22f * u * u * 0.6f) * R, (0.62f - 0.42f * u * u) * R); for (int i = 0; i < 4; i++) { float u = -1.9f + 0.95f * i; p.Capsule(B(u), B(u + 0.95f), r0, r0, on); } }
        // the hollow between eye and mouth, and the bridge
        p.Group(0.8f * R); V root = mid + new V(0, 0.2f * R, 0.55f * R), nose = On(0, yTop + 0.02f * tall); p.Capsule(root, nose, 0.42f * R, 0.62f * R, on);
        // the mouth runs round the front of the muzzle, a little up at its corners
        float ym = yLow + 0.40f * tall; var line = new V[7]; for (int i = 0; i < 4; i++) { float u = i / 3f; line[3 + i] = On(u * 0.98f * wide, ym + 0.12f * tall * u * u); line[3 - i] = line[3 + i] with { X = -line[3 + i].X }; } float lr = 0.13f * tall; p.Group(0.7f * lr); for (int i = 0; i < 6; i++) foreach (int k in new[] { 1, -1 }) { V up = new(0, k * 0.95f * lr, -0.55f * lr); p.Capsule(line[i] + up, line[i + 1] + up, lr, lr, on); }
        float cut = 0.055f * tall; for (int i = 0; i < 6; i++) { V fwd = new(0, 0, 0.35f * lr); p.Cut(line[i] + fwd, line[i + 1] + fwd, 1.3f * cut, 1.3f * cut, cut); }
        // nostrils: wide apart, slanting
        float yn = yTop - 0.10f * tall, xn = 0.24f * wide; V nl = On(xn, yn); p.Group(0.5f * xn); foreach (int k in new[] { 1, -1 }) p.Capsule(nl with { X = k * 1.25f * xn, Z = nl.Z - 0.25f * xn }, nl with { X = k * 0.7f * xn, Y = nl.Y + 0.6f * xn, Z = nl.Z - 0.1f * xn }, 0.52f * xn, 0.42f * xn, on);
        // bare skin
        p.Tone(mid - V.Up * (0.2f * R), new V(0, ym, zEnd), 2.0f * half, 1.55f * wide, bare); foreach (var (E, _, r) in o.Looks) p.Tone(E, E - V.Up * (1.5f * r), 2.3f * r, 2.1f * r, bare); foreach (int k in new[] { 1, -1 }) p.Tone(line[3 + k], line[3 + 3 * k], 1.1f * wide, 0.9f * wide, bare); for (int i = 0; i < 6; i++) p.Tone(line[i] - V.Up * (0.8f * lr), line[i + 1] - V.Up * (0.8f * lr), 1.5f * lr, 1.5f * lr, lip);
        foreach (int k in new[] { 1, -1 }) { V n = new(k * xn, yn, nl.Z + 0.28f * xn), m = n + new V(k * 0.32f * xn, 0.24f * xn, -0.12f * xn); p.Cut(n, m, 0.30f * xn, 0.24f * xn, 0.2f * xn); p.Paint(n, m, 0.44f * xn, 0.36f * xn, dark); } for (int i = 0; i < 6; i++) { V fwd = new(0, 0, 0.2f * lr); p.Paint(line[i] + fwd, line[i + 1] + fwd, 1.55f * cut, 1.55f * cut, dark); }
    }
    static void Trunk(Pelt p, Body o, Fields card)
    {
        var b = o.Beast; float ribs = card.Number("ribs", 0), m = card.Number("muscle", 1); if (b.Legs.Count < 4) return; Leg fore = null, hind = null; foreach (var l in b.Legs) if (l.Side > 0) { if (l.Pair == 0) hind = l; else fore = l; } if (fore == null || hind == null) return; int on = -1; Flesh f = null; Flesh.Cut c = null; for (int i = 0; i < b.Thing.Parts.Count; i++) if ((b.Roles[i] & Role.Carries) != 0 && b.Thing.Parts[i].Shape is Flesh.Cut q && q.Of.Rings.Length > (f?.Rings.Length ?? 3)) { f = q.Of; c = q; on = i; } if (f == null) return;
        float z0 = fore.At[0].Z, z1 = hind.At[0].Z, l0 = z0 - z1; (V At, Ring R, float S) Slice(float z) { float best = 1e9f, at = 0; for (float s = 0; s < f.Rings.Length - 1; s += 0.1f) { float d = MathF.Abs(f.Of(s).Middle.Z - z); if (d < best) { best = d; at = s; } } var r = f.Of(at); return (r.Middle, r, at); } int Bone(float z) { int who = on; float best = 1e9f; for (int i = 0; i < b.Thing.Parts.Count; i++) if (b.Thing.Parts[i].Shape is Flesh.Cut q && q.Of == f) { float d = MathF.Abs(b.Thing.Parts[i].Middle.Z - z); if (d < best) { best = d; who = i; } } return who; }
        if (ribs > 0) for (int i = 0; i < 7; i++)
            {   // hollows between the ribs, each leaning back as it goes down
                float z = z0 - l0 * (0.26f + 0.075f * i); var (_, r, s) = Slice(z); var (_, r2, s2) = Slice(z - 0.09f * l0); float w = r.Wide, cut = 0.035f * ribs * w * (1 - MathF.Abs(i - 3) * 0.12f); foreach (int k in new[] { 1, -1 }) { V a = f.At(s, k * 0.95f), e = f.At(s2, k * 2.0f), mid = f.At((s + s2) / 2, k * 1.5f); V n = new(k * cut * 0.35f, 0, 0); p.Cut(a + n, mid + n, 0.6f * cut, cut, 3.2f * cut); p.Cut(mid + n, e + n, cut, 0.5f * cut, 3.2f * cut); }
            }
        if (card.Has("silver")) { uint grey = card.Colour("silver", 0x8a8782); V tail = Slice(z1 - 0.05f * l0).R.A, mane = Slice(z1 + 0.62f * l0).R.A; float broad = Slice(z1 + 0.3f * l0).R.Wide; p.Tone(tail, mane, 1.15f * broad, 1.05f * broad, grey); }   /* the saddle of an old one */
        if (m > 0) { var (at, r, s) = Slice(z0 + 0.02f * l0); foreach (int k in new[] { 1, -1 }) { V a = f.At(s, k * 2.1f), e = f.At(MathF.Min(f.Rings.Length - 1.01f, s + 1.2f), k * 2.4f); p.Group(0.6f * r.Wide); p.Capsule(a - (a - at) * 0.42f, e - (e - f.Of(MathF.Min(f.Rings.Length - 1.01f, s + 1.2f)).Middle) * 0.5f, 0.42f * r.Wide * (1 + 0.1f * m), 0.34f * r.Wide, Bone(at.Z)); } }   // the breast, in two halves
    }
    static void Face(Pelt p, Body o, Fields card, Flesh head, int on)
    {
        float brow = card.Number("brow", 1), cheek = card.Number("cheek", 1); uint rim = 0x17110d; if (o.Looks.Count >= 2)
        {
            V e0 = (o.Looks[0].At + o.Looks[1].At) * 0.5f; int last = head.Rings.Length - 1; V nose = head.Rings[last].Middle, t = (nose - e0).Unit; float r = o.Looks[0].R, wide = 0; foreach (var q in head.Rings) wide = MathF.Max(wide, q.Wide); float big = MathF.Max((nose - e0).Length, 1.6f * wide); p.Near(e0 + t * (0.38f * (nose - e0).Length), 1.75f * big, card.Number("fine", 3.2f));
            if (card.Number("ape", 0) > 0) { Ape(p, o, card, head, on); brow *= 0.4f; }   /* before the sockets are cut, or it would close them */
            foreach (var (E, n0, R) in o.Looks)
            {
                float s = MathF.Sign(E.X); V n = n0, up = (V.Up - n * V.Dot(V.Up, n)).Unit, fw = V.Cross(up, n).Unit; if (V.Dot(fw, t) < 0) fw = -fw; p.Cut(E + n * (0.95f * R), E + n * (0.95f * R), 1.05f * R, 1.05f * R, 0.55f * R);
                V Lid(float a, float h) => E + (n * (MathF.Cos(a) * MathF.Cos(h)) + fw * MathF.Sin(a) + up * (MathF.Cos(a) * MathF.Sin(h))) * (1.03f * R); foreach (var (h, thick) in new[] { (0.88f, 0.30f), (-0.84f, 0.24f) }) { p.Group(0.22f * R); for (int i = 0; i < 4; i++) { float a = -1.45f + 0.725f * i, c = a + 0.725f; float Bow(float x) => h * MathF.Max(0.12f, MathF.Cos(x * 1.02f)); p.Capsule(Lid(a, Bow(a)), Lid(c, Bow(c)), thick * R, thick * R, on); } }
                p.Paint(E, E, 1.24f * R, 1.24f * R, rim); p.Paint(E + fw * (1.1f * R) - up * (0.1f * R), E + fw * (1.75f * R) - up * (0.55f * R), 0.32f * R, 0.12f * R, rim);
                if (brow > 0) { p.Group(1.1f * R); p.Capsule(E + up * (1.45f * R) - n * (0.35f * R) - fw * (1.0f * R), E + up * (1.35f * R) - n * (0.3f * R) + fw * (0.9f * R), 0.62f * brow * R, 0.72f * brow * R, on); }
                if (cheek > 0) { V under = E - up * (1.9f * R) - n * (0.75f * R); p.Group(1.8f * R); p.Capsule(under + fw * (0.6f * R), under - fw * (2.4f * R) - n * (0.5f * R), 0.62f * cheek * R, 0.9f * cheek * R, on); }
            }
            V over = head.At(0, 0); { float best = 1e9f, at = 0; for (float s = 0; s < last; s += 0.1f) { float d = MathF.Abs(V.Dot(head.Of(s).Middle - e0, t)); if (d < best) { best = d; at = s; } } V a = head.At(MathF.Max(0, at - 0.8f), 0), c = head.At(MathF.Min(last, at + 0.35f), 0); if (brow > 0) p.Cut(a + V.Up * (0.45f * r), c + V.Up * (0.35f * r), 0.45f * brow * r, 0.6f * brow * r, 1.3f * r); }
        }
        if (o.Coat.Pattern == Pattern.Stripes && o.Looks.Count >= 2)
        {   // what every striped cat wears in its face: lines over the brow and back over the cheek
            var (E, n0, R) = o.Looks[0]; var (F, _, _) = o.Looks[1]; V m = (E + F) * 0.5f, half = E - m; float L = half.Length; V Lay(V p) { float best = 1e9f, at = 0; int turns = head.Rings.Length - 1; for (float s = 0; s < turns; s += 0.1f) { float d = MathF.Abs(head.Of(s).Middle.Z - p.Z); if (d < best) { best = d; at = s; } } var r = head.Of(at).Middle; float ang = MathF.Atan2(p.X, p.Y - r.Y); return head.At(at, ang); }
            foreach (float x in new[] { 0f, 0.34f, -0.34f, 0.72f, -0.72f }) { V a = Lay(m + new V(x * 0.75f * L, 1.0f * L, (0.62f - 0.5f * MathF.Abs(x)) * L)), b = Lay(m + new V(x * 1.05f * L, 1.4f * L, -0.5f * L)), e = Lay(m + new V(x * 1.15f * L, 1.4f * L, -1.7f * L)); V w = V.Up + V.Ahead * 0.5f; p.Mark(a, b, 0.08f * L, 0.14f * L, w); p.Mark(b, e, 0.14f * L, 0.17f * L, w); }
            foreach (int k in new[] { 1, -1 }) for (int i = 0; i < 3; i++) { V a = Lay(m + new V(k * (1.35f + 0.1f * i) * L, -(0.05f + 0.42f * i) * L, -(0.35f - 0.12f * i) * L)), b = Lay(m + new V(k * 1.6f * L, -(0.12f + 0.5f * i) * L, -1.7f * L)); p.Mark(a, b, 0.09f * L, 0.17f * L, new V(k, 0, 0.2f)); }
        }
        float muzzle = card.Number("muzzle", 0); if (muzzle > 0 && o.Noses.Count > 0 && o.Looks.Count >= 2)
        {   // two pads under the nose with the furrow between them, the chin, a broad bridge from between the eyes, and the line of the mouth
            var part = o.B.Thing.Parts[o.Noses[0]]; V N = part.Pose.Place(part.Middle), eyes = (o.Looks[0].At + o.Looks[1].At) * 0.5f, t = (N - eyes).Unit, up = (V.Up - t * V.Dot(V.Up, t)).Unit, x = V.Right; float q = 0.62f * MathF.Abs(o.Looks[0].At.X) * muzzle, lng = card.Number("snout", 1), chin = card.Number("chin", 1); V At(float a, float b, float c) => N + x * (a * q) + V.Up * (b * q) + V.Ahead * (c * q); uint pale = card.Has("pale") ? card.Colour("pale", 0) : 0;
            p.Group(0.9f * q); p.Capsule(eyes + up * (0.35f * q) + t * (0.3f * q), N - V.Ahead * (0.74f * q) - V.Up * (0.04f * q), 0.95f * q, 0.70f * q, on); p.Group(0.5f * q); foreach (int k in new[] { 1, -1 }) p.Capsule(At(0.50f * k, -0.62f, -0.55f), At(0.78f * k, -0.70f, -0.75f - 1.2f * lng), 0.66f * q, 0.72f * q, on);
            if (chin > 0) { p.Group(0.4f * q); p.Capsule(At(0, -1.52f, -0.75f), At(0, -1.55f, -1.6f - lng), 0.42f * chin * q, 0.62f * q, on); }
            void Line(uint c, float r, params V[] l) { for (int i = 0; i + 1 < l.Length; i++) { p.Cut(l[i], l[i + 1], r, r, 1.3f * r); p.Paint(l[i], l[i + 1], 1.7f * r, 1.7f * r, c); } } Line(0x1a100c, 0.075f * q, At(0, -0.35f, 0.12f), At(0, -1.12f, 0.02f)); foreach (int k in new[] { 1, -1 }) Line(0x1a100c, 0.095f * q, At(0, -1.12f, 0.02f), At(0.62f * k, -1.36f, -0.35f), At(1.15f * k, -1.22f, -1.0f - 0.4f * lng), At(1.42f * k, -0.98f, -1.5f - 1.0f * lng));
            if (card.Has("mask")) { uint bare = card.Colour("mask", 0); foreach (var (E, n, R) in o.Looks) { p.Tone(E, E - V.Up * (1.2f * R), 2.5f * R, 2.6f * R, bare); p.Tone(E, new V(0, E.Y, E.Z + 0.6f * R), 2.0f * R, 2.0f * R, bare); } p.Tone(eyes, N, 1.7f * q, 1.6f * q, bare); foreach (int k in new[] { 1, -1 }) p.Tone(At(0.5f * k, -0.6f, -0.4f), At(0.9f * k, -0.9f, -1.6f - lng), 1.5f * q, 1.4f * q, bare); p.Tone(At(0, -1.5f, -0.6f), At(0, -1.7f, -1.8f), 1.2f * q, 1.2f * q, bare); }   // the bare face of apes
            if (pale != 0) { foreach (int k in new[] { 1, -1 }) p.Tone(At(0.55f * k, -0.72f, -0.5f), At(0.75f * k, -0.8f, -1.0f - 0.6f * lng), 0.95f * q, 0.8f * q, pale); p.Tone(At(0, -1.6f, -0.7f), At(0, -1.9f, -2.2f), 0.75f * q, 0.8f * q, pale); foreach (var (E, n, R) in o.Looks) p.Tone(E - V.Up * (0.9f * R), E - V.Up * (1.3f * R), 1.0f * R, 0.9f * R, pale); }
        }
        else foreach (var (line, r) in o.Lips) for (int i = 0; i + 1 < line.Length; i++) { p.Cut(line[i], line[i + 1], 1.5f * r, 1.5f * r, 1.6f * r); p.Paint(line[i], line[i + 1], 2.4f * r, 2.4f * r, 0x1c1210); }
        if (card.Number("nostril", 0) is > 0 and var open)
        {   // two holes in the end of the snout, long and slanting, with a rim that stands up a little
            int last = head.Rings.Length - 1; float s = MathF.Max(0, last - card.Number("nostril back", 0.7f)), w = head.Of(s).Wide * open; foreach (int k in new[] { 1, -1 }) { V a = head.At(s, k * 0.75f), n = head.Normal(s, k * 0.75f), b = head.At(MathF.Max(0, s - 0.35f), k * 1.05f); V d = (b - a).Unit * (1.3f * w); p.Group(0.8f * w); p.Capsule(a - n * (0.5f * w) + d * 0.5f, a - n * (0.5f * w) - d * 0.3f, 1.1f * w, 1.1f * w, on); p.Cut(a + d * 0.4f + n * (0.35f * w), a - d * 0.3f + n * (0.35f * w), 0.45f * w, 0.6f * w, 0.35f * w); p.Paint(a + d * 0.4f + n * (0.1f * w), a - d * 0.3f + n * (0.1f * w), 0.55f * w, 0.7f * w, 0x120c0a); }
        }
        foreach (int i in o.Noses)
        {   // nostrils: the nose itself is a piece of its own, wet and dark; the skin draws up to it
            var q = o.B.Thing.Parts[i]; V mid = q.Pose.Place(q.Middle); float w = q.Half.X; p.Cut(mid - V.Up * (0.9f * q.Half.Y) + V.Ahead * (1.0f * q.Half.Z), mid - V.Up * (q.Half.Y + 1.5f * w) + V.Ahead * (0.3f * q.Half.Z), 0.14f * w, 0.12f * w, 0.35f * w);
        }
    }
}
