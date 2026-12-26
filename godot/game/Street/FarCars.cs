using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Cars in the towns of the far islands, on the streets of their plan (core/City/FarPlan.cs): on the right, round the corners, away from a monster as fast as they can. A picture only, like FarPeople, which owns and moves them.</summary>
public sealed class FarCars
{
    public const int Most = 70; struct One { public bool There, Back; public int Isle, Street, Kind; public float T, V, Wait, X, Y, Z, Yaw, Pitch; }
    readonly World w; readonly One[] all = new One[Most]; readonly Herd[] herds = new Herd[3]; readonly Rng dice = new(0xca12u); readonly Dictionary<int, Dictionary<(int, int), List<int>>> ends = new(); public int Count { get; private set; }
    public FarCars(Node3D parent, World world)
    {
        w = world; var box = new Aabb(new(-6e4f, -200, -6e4f), new(1.2e5f, 2000, 1.2e5f)); var paint = Surfaces.Mat("street/car"); for (int k = 0; k < 3; k++) herds[k] = new Herd(parent, "CarsOfTheIsles" + k, box, Most, k == 2 ? 3 : 1.7f, new Mesh[] { CarShapes.Make(k, paint, 1), CarShapes.Make(k, paint, 2), CarShapes.Make(k, paint, 3) }, new[] { 60f, 18, 3 }, new[] { 14, Most, Most }, 40) { ShadowFrom = 15 };
        for (int i = 0; i < Most; i++) all[i].Kind = i % 9 == 4 ? 2 : i % 4 == 1 ? 1 : 0;
    }
    static (int, int) Key(float x, float z) => ((int)MathF.Round(x / 4), (int)MathF.Round(z / 4));
    /// <summary>Which streets meet at each crossing of an island.</summary>
    Dictionary<(int, int), List<int>> Ends(int isle)
    {
        if (ends.TryGetValue(isle, out var d)) return d; ends[isle] = d = new(); var s = w.Isles.All[isle].Plan.Streets; void Add((int, int) k, int i) { if (!d.TryGetValue(k, out var l)) d[k] = l = new(); l.Add(i); } for (int i = 0; i < s.Count; i++) { Add(Key(s[i].X0, s[i].Z0), i); Add(Key(s[i].X1, s[i].Z1), i); } return d;
    }
    static float Long(in FarPlan.Street s) => MathF.Sqrt((s.X1 - s.X0) * (s.X1 - s.X0) + (s.Z1 - s.Z0) * (s.Z1 - s.Z0));
    /// <summary>streets: those within reach of the camera. ran: tells of a car that was trodden on.</summary>
    public void Step(Camera3D cam, List<(int Isle, int Street)> streets, float reach, bool first, float dt, Action<float, float, float, float, Monster> ran)
    {
        var eye = cam.GlobalPosition; Count = 0; int most = Math.Min(Most, (int)(streets.Count * 0.7f * Quality.Now.Things)), fresh = first ? 20 : 2; foreach (var h in herds) h.Begin(cam, Quality.Now.Things, Quality.ShadowReach); for (int i = 0; i < Most; i++)
        {
            ref One c = ref all[i]; if (!c.There)
            {
                if ((c.Wait -= dt) > 0 || streets.Count == 0 || i >= most || fresh-- <= 0) continue; var (isle, no) = FarPeople.Nearest(w, streets, dice, eye, 3); var q = w.Isles.All[isle]; var s0 = q.Plan.Streets[no]; float mx = q.X + (s0.X0 + s0.X1) / 2 - eye.X, mz = q.Z + (s0.Z0 + s0.Z1) / 2 - eye.Z; if (!first && mx * mx + mz * mz < 300 * 300) continue;
                c.There = true; c.Isle = isle; c.Street = no; c.Back = dice.Chance(0.5f); c.T = dice.Range(4, Long(s0) - 4); c.V = 7; c.Yaw = 1e9f;
            }
            var o = w.Isles.All[c.Isle]; if (!w.Isles.There(o.Food)) { c.There = false; continue; } var s = o.Plan.Streets[c.Street]; float l = Long(s), ux = (s.X1 - s.X0) / l, uz = (s.Z1 - s.Z0) / l; if (c.Back) { ux = -ux; uz = -uz; } float x0 = o.X + (c.Back ? s.X1 : s.X0), z0 = o.Z + (c.Back ? s.Z1 : s.Z0), lane = 0.5f * s.Half;
            Monster of = null; float d = 1e9f; foreach (var m in w.Monsters) { if (!m.Alive || m.R < 1) continue; float mx = c.X - m.X, mz = c.Z - m.Z, q = MathF.Sqrt(mx * mx + mz * mz) - m.R; if (c.Yaw < 1e8f && q < d) { d = q; of = m; } }
            if (of != null && d < -0.1f * of.R && of.Y < c.Y + of.R) { c.There = false; c.Wait = 20; ran(c.X, c.Y, c.Z, 1.6f, of); continue; }
            bool afraid = of != null && d < 11 * of.R + 25; if (afraid && d > 1.5f * of.R && (of.X - c.X) * ux + (of.Z - c.Z) * uz > 0 && c.T > 8 && c.T < l - 8) { c.Back = !c.Back; c.T = l - c.T; continue; }   // it turns round
            c.V = Mathf.MoveToward(c.V, afraid ? 15 : 8, (afraid ? 5 : 2) * dt); if (l - c.T < 12 && !afraid) c.V = Mathf.Min(c.V, 5); c.T += c.V * dt; if (c.T >= l)
            {   // round the corner: away from the monster, or where the dice say, back only at a dead end
                float ex = c.Back ? s.X0 : s.X1, ez = c.Back ? s.Z0 : s.Z1; var on = Ends(c.Isle)[Key(ex, ez)]; int pick = c.Street; float best = -1e9f; foreach (int n in on) { if (n == c.Street) continue; var q = o.Plan.Streets[n]; bool back = Key(q.X1, q.Z1) == Key(ex, ez); float tx = o.X + (back ? q.X0 : q.X1), tz = o.Z + (back ? q.Z0 : q.Z1), good = afraid ? MathF.Sqrt((tx - of.X) * (tx - of.X) + (tz - of.Z) * (tz - of.Z)) : dice.Next(); if (good > best) { best = good; pick = n; } }
                if (pick == c.Street) c.Back = !c.Back; else c.Back = Key(o.Plan.Streets[pick].X1, o.Plan.Streets[pick].Z1) == Key(ex, ez); c.Street = pick; c.T = 0; continue;
            }
            float px = x0 + ux * c.T - uz * lane, pz = z0 + uz * c.T + ux * lane; if (c.Yaw > 1e8f) { c.X = px; c.Z = pz; c.Yaw = MathF.Atan2(ux, uz); } float near = 1 - MathF.Exp(-6 * dt); if (MathF.Abs(px - c.X) + MathF.Abs(pz - c.Z) > 14) { c.X = px; c.Z = pz; } float ox = c.X, oz = c.Z; c.X += (px - c.X) * near; c.Z += (pz - c.Z) * near;   // it cuts the corner a little
            float gx = c.X - eye.X, gz = c.Z - eye.Z; if (gx * gx + gz * gz > reach * reach) { c.There = false; continue; } if ((c.X - ox) * (c.X - ox) + (c.Z - oz) * (c.Z - oz) > 1e-5f) c.Yaw += Num.AngDiff(c.Yaw, MathF.Atan2(c.X - ox, c.Z - oz)) * MathF.Min(1, 8 * dt);
            float sn = MathF.Sin(c.Yaw), cs = MathF.Cos(c.Yaw), a = w.Island.HeightAt(c.X + 1.4f * sn, c.Z + 1.4f * cs), b = w.Island.HeightAt(c.X - 1.4f * sn, c.Z - 1.4f * cs); c.Y = (a + b) / 2; c.Pitch = -MathF.Atan2(a - b, 2.8f); Count++;
            var h = herds[c.Kind]; var f = h.One; var t = new Basis(Vector3.Up, c.Yaw) * new Basis(Vector3.Right, c.Pitch); f[0] = t.X.X; f[1] = t.Y.X; f[2] = t.Z.X; f[3] = c.X; f[4] = t.X.Y; f[5] = t.Y.Y; f[6] = t.Z.Y; f[7] = c.Y + 0.04f; f[8] = t.X.Z; f[9] = t.Y.Z; f[10] = t.Z.Z; f[11] = c.Z; f[12] = i * 0.7548776f % 1; f[13] = 0.45f; f[14] = 0; f[15] = 0; h.Put(i, 1);
        }
        foreach (var h in herds) h.End();
    }
    /// <summary>Is a car off its island's streets? (--folk)</summary>
    public int Lost() { int n = 0; foreach (var c in all) if (c.There && c.Yaw < 1e8f) { var o = w.Isles.All[c.Isle]; var s = o.Plan.Streets[c.Street]; float l = Long(s), ux = (s.X1 - s.X0) / l, uz = (s.Z1 - s.Z0) / l, x = c.X - o.X - s.X0, z = c.Z - o.Z - s.Z0; if (MathF.Abs(x * uz - z * ux) > 12) n++; } return n; }
}
