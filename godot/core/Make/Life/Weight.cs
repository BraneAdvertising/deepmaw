using System;

namespace Making.Life;

/// <summary>What a body wants to do, pulled through its weight. A dancer (Dancer.cs) works out where trunk and limbs shall be; here each of them hangs on a spring: strong and quick for what is short and stiff, slow and swinging for what is long, heavy or loose. What is flung about by the trunk (an ear, a tail, a lid, a lampshade, the candles on a cake) follows late, goes too far and comes back. All springs come out of lengths, stuffs and roles; none belongs to a certain thing. The feet are not in it: the legs reach for the ground after the trunk has been pulled, so what stands keeps its place.</summary>
sealed class Weight
{
    const float G = 9.81f; readonly Thing thing; readonly Beast beast; readonly Limbs limbs; readonly int n;
    /* the trunk: how far it is turned, pushed and pressed; one number each */ public struct Spring { public float X, V; public void Pull(float to, float w, float z, float dt, float push = 0) { V += (w * w * (to - X) - 2 * z * w * V + push) * dt; X += V * dt; } }
    public Spring Pitch, Roll, Drop, Flat, Shift, Shear; readonly float trunk, damp, soft, high; float speedY, heightY; float tense, tenseNod; readonly bool bare; readonly bool[] muscle; readonly float[] most1; bool begun;
    /* what hangs: for each part (of a thing: for each limb, then its thin parts) a turning vector about its joint */ readonly V[] x, v, tip, wasTip, fling; readonly float[] quick, lazy, reach, flung; readonly V[] at, way; readonly int[] on; public readonly bool[] Loose; readonly bool[] seen;
    public Weight(Thing t, Beast b, Limbs l, float hip)
    {
        thing = t; beast = b; limbs = l; high = MathF.Max(1e-3f, t.Size.Y); n = b != null ? t.Parts.Count : l.All.Count + t.Parts.Count; x = new V[n]; v = new V[n]; tip = new V[n]; wasTip = new V[n]; fling = new V[n]; quick = new float[n]; lazy = new float[n]; reach = new float[n]; flung = new float[n]; at = new V[n]; way = new V[n]; on = new int[n]; Loose = new bool[n]; seen = new bool[n]; muscle = new bool[n]; most1 = new float[n]; Array.Fill(most1, 0.7f); bare = l != null && l.Legs == 0; float hard = 0, w = 0; foreach (var p in t.Parts) { hard += p.Stuff.Hard * p.Weight; w += p.Weight; } hard = w > 0 ? hard / w : 0.3f;
        if (b != null)
        {
            trunk = 3.4f * MathF.Sqrt(G / MathF.Max(0.02f, hip)); damp = 0.38f; soft = 0.25f; foreach (var r in b.Rows)
            {
                float whole = 0.02f; foreach (int i in r.Bones) whole += 1.4f * MathF.Max(t.Parts[i].Half.X, MathF.Max(t.Parts[i].Half.Y, t.Parts[i].Half.Z)); /* how quick, how soon at rest, how much it is flung: muscles hold a neck, nothing holds an ear */ var (k, z, f) = r.Role switch { Role.Neck => (3.6f, 0.42f, 0.13f), Role.Hears => (1.7f, 0.16f, 0.75f), Role.Swings => (2.1f, 0.22f, 0.5f), Role.CutsAir => (2.8f, 0.3f, 0.3f), Role.CutsWater => (2.6f, 0.3f, 0.35f), Role.Grips => (2.4f, 0.32f, 0.3f / MathF.Max(1, 0.4f * r.Bones.Length)), _ => (3.8f, 0.45f, 0.12f) };
                foreach (int i in r.Bones) { Loose[i] = true; quick[i] = MathF.Min(40, k * MathF.Sqrt(G / whole)); lazy[i] = z; flung[i] = f; muscle[i] = r.Role is Role.Neck or Role.Carries or Role.CutsAir or Role.CutsWater; most1[i] = MathF.Min(0.7f, 1.3f / r.Bones.Length); at[i] = b.Joint[i]; V d = b.Out[i]; var p = t.Parts[i]; V m = p.Pose.Place(p.Middle) - b.Joint[i]; if (m.Length > 1e-4f) d = m.Unit; reach[i] = MathF.Max(0.15f * whole, 2 * m.Length); way[i] = d; on[i] = p.Parent; }
            }
            return;
        }
        trunk = MathF.Min(34, (2.1f + 3.6f * hard) * MathF.Sqrt(G / high)); damp = 0.13f + 0.14f * hard; soft = (1 - hard) * (1 - hard); for (int k = 0; k < l.All.Count; k++) { var o = l.All[k]; if (o.Kind is Limb.Leg or Limb.Rail) continue; V m = o.End - o.At; float r = MathF.Max(0.02f * high, m.Length); Loose[k] = true; at[k] = o.At; way[k] = m.Unit; reach[k] = r; quick[k] = MathF.Min(40, (o.Kind == Limb.Flap ? 1.6f : 2.6f) * MathF.Sqrt(G / r)); lazy[k] = o.Kind == Limb.Flap ? 0.14f : 0.18f; flung[k] = o.Kind == Limb.Flap ? 0.7f : 0.8f; muscle[k] = o.Kind != Limb.Flap; on[k] = -1; }
        // thin things that stand on something: candles, stalks, aerials
        for (int i = 0; i < t.Parts.Count; i++) { int k = l.All.Count + i; var p = t.Parts[i]; if (l.Of[i] >= 0 && l.All[l.Of[i]].Kind is Limb.Leg or Limb.Rail) continue; var (lo, hi) = Jobs.Span(p); float tall = hi - lo, wide = 2 * MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z)); if (p.Weight > 0.02f * t.Weight || tall < 0.1f * high || tall < 3 * wide || p.Stuff.Hard > 0.7f && wide > 0.03f * high) continue; bool braced = false; foreach (var q in t.Parts) if (q.Parent == i && q.Weight > p.Weight) braced = true; if (braced || Upheld(i, hi)) continue; V c = p.Pose.Place(p.Middle); Loose[k] = true; at[k] = c with { Y = lo }; way[k] = V.Up; reach[k] = tall; quick[k] = MathF.Min(40, 2.4f * MathF.Sqrt(G / tall)); lazy[k] = 0.12f; flung[k] = 0.9f; on[k] = i; }
    }
    /// <summary>Something larger rests on its upper end: a stick in the back of a chair does not sway.</summary>
    bool Upheld(int i, float top) { var p = thing.Parts[i]; V c = p.Pose.Place(p.Middle); for (int k = 0; k < thing.Parts.Count; k++) { if (k == i) continue; var q = thing.Parts[k]; if (q.Weight < 0.5f * p.Weight) continue; V m = q.Pose.Place(q.Middle); var (lo, hi) = Jobs.Span(q); float r = MathF.Max(q.Half.X, MathF.Max(q.Half.Y, q.Half.Z)); if (lo < top + 0.03f * high && hi > top - 0.02f * high && lo > c.Y - 0.2f * high && (m.X - c.X) * (m.X - c.X) + (m.Z - c.Z) * (m.Z - c.Z) < r * r) return true; } return false; }

    /// <summary>The trunk: its six numbers go in as they are wanted and come out as the weight lets them. landing: metres a second at which it came down in this step, 0: it did not.</summary>
    public void Trunk(ref float pitch, ref float roll, ref float drop, ref float flat, ref float shift, ref float shear, float landing, float height, float dt, float beat, float nods)
    {
        if (!begun) { Pitch.X = pitch; Roll.X = roll; Drop.X = drop; Flat.X = flat; Shift.X = shift; Shear.X = shear; heightY = height; begun = true; } /* who wants to move quicker tenses his muscles: the springs grow stiffer with the beat, or a heavy body would swallow the whole movement */ tense = 6.9f * beat; tenseNod = 6.9f * nods; float w = MathF.Min(40, MathF.Sqrt(trunk * trunk + tense * tense)) /* more would not hold at sixty steps a second */, wn = MathF.Min(40, MathF.Sqrt(trunk * trunk + tenseNod * tenseNod)), z = damp, up = (height - heightY) / dt, a = Math.Clamp((up - speedY) / dt, -6 * G, 6 * G); speedY = up; heightY = height; if (landing > 0) { Drop.V += (beast != null ? 0.5f : 0.08f + 0.5f * soft) * landing; Flat.V += (beast != null ? 0.2f : 0.06f + 2.6f * soft) * landing / high; /* wood hardly gives, jelly does */ }
        Pitch.Pull(pitch, wn, z + (bare ? 0.35f : 0.12f), dt); Roll.Pull(roll, w * 0.85f, z, dt); Drop.Pull(drop, w, z + 0.08f, dt); Shift.Pull(shift, w * 0.85f, z + 0.05f, dt); Shear.Pull(shear, w * 0.8f, z, dt); Flat.Pull(flat, MathF.Min(30, w * (1.5f - 0.6f * soft)), z, dt, 1.1f * soft * a / high); { float most = MathF.Max(MathF.Abs(flat), 0.08f + 0.42f * soft); Flat.X = Math.Clamp(Flat.X, -most, most); } pitch = Pitch.X; roll = Roll.X; drop = Drop.X; flat = Flat.X; shift = Shift.X; shear = Math.Clamp(Shear.X, -0.7f, 0.7f);
    }

    /// <summary>The turn of what hangs at i, given the one it wants and the pose of what carries it.</summary>
    public V Hung(int i, V want, in Pose body, float dt)
    {
        V p = body.Place(at[i] + way[i] * reach[i]); float r = reach[i]; if (!seen[i]) { seen[i] = true; x[i] = want; tip[i] = wasTip[i] = p; return want; }
        V a = (p - tip[i] - (tip[i] - wasTip[i])) * (1 / (dt * dt)); wasTip[i] = tip[i]; tip[i] = p; float most = 5 * G, l = a.Length; if (l > most) a = a * (most / l); fling[i] = V.Mix(fling[i], a, 0.4f); a = fling[i]; /* seen from the body */ V own = new(V.Dot(a, body.Right), V.Dot(a, body.Up), V.Dot(a, body.Ahead)); V push = V.Cross(way[i], own) * (-flung[i] / r); float w = quick[i], z = lazy[i]; if (muscle[i]) { float t = MathF.Max(tense, tenseNod); w = MathF.Min(40, MathF.Sqrt(w * w + t * t)); }
        v[i] += ((want - x[i]) * (w * w) - v[i] * (2 * z * w) + push) * dt; x[i] += v[i] * dt; V off = x[i] - want; float far = off.Length; if (far > most1[i]) { x[i] = want + off * (most1[i] / far); v[i] = v[i] * 0.7f; } return x[i];
    }
}
