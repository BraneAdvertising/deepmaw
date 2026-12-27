using System;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>A quiet light along the foot of every wall that hides the person who crouches beside it (core/Modes/Shelter.cs). Only for that player, only while crouching and only close by. It does not depend on the monsters.</summary>
public partial class ShelterView : MeshInstance3D
{
    readonly Shelter.Foot[] feet = new Shelter.Foot[Shelter.Ways]; readonly Vector3[] outward = new Vector3[Shelter.Ways]; readonly ImmediateMesh strip = new(); float light, next; int found; static readonly Color Tone = new(0.93f, 0.9f, 0.8f); /* no monster wears this colour */
    /// <summary>How many of the ways round end at a wall that hides, for tests.</summary>
    public int Found => light > 0 ? found : 0;
    Vector3 sign; bool signed;
    /// <summary>The nearest place of what hides that is in the picture and not behind the person; it glides along as one creeps.</summary>
    public Vector2? Sign(Camera3D eye, Rect2 person)
    {
        if (Found == 0) { signed = false; return null; } var z = eye.GetViewport().GetVisibleRect().Size; float best = 1e9f; Vector3 to = default; var free = person.Grow(0.05f * z.Y); foreach (var f in feet) { if (!f.There || f.Sure < 0.4f) continue; var at = new Vector3(f.X, floor + 0.9f, f.Z); if (eye.IsPositionBehind(at)) continue; var p = eye.UnprojectPosition(at); if (p.X < 0.06f * z.X || p.X > 0.94f * z.X || p.Y < 0.2f * z.Y || p.Y > 0.8f * z.Y || new Rect2(p - new Vector2(0.06f * z.X, 0.05f * z.Y), new Vector2(0.12f * z.X, 0.07f * z.Y)).Intersects(free)) continue; float v = f.Far + (signed ? 0.6f * at.DistanceTo(sign) : 0); if (v < best) { best = v; to = at; } }
        if (best > 1e8f) { signed = false; return null; } sign = signed ? sign.Lerp(to, 1 - MathF.Exp(-8 * (float)GetProcessDeltaTime())) : to; signed = true; return eye.IsPositionBehind(sign) ? null : eye.UnprojectPosition(sign);
    }
    float floor;
    public override void _Ready() { Mesh = strip; CastShadow = ShadowCastingSetting.Off; Visible = false; MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true }; }
    /// <summary>Before the match: drawn once, so that its program is there.</summary>
    public void Warm(Vector3 at) { strip.ClearSurfaces(); strip.SurfaceBegin(Mesh.PrimitiveType.Triangles); foreach (var o in new[] { Vector3.Zero, Vector3.Up, Vector3.Right }) { strip.SurfaceSetColor(new Color(Tone, 0.01f)); strip.SurfaceAddVertex(at + o); } strip.SurfaceEnd(); Visible = true; }
    /// <summary>In every picture. on: the player's own person crouches and is on foot; at: where it stands in this picture; ground: height of the ground.</summary>
    public void Draw(bool on, Vector3 at, Survival g, Maker maker, Func<float, float, float> ground, float dt)
    {
        light = Mathf.MoveToward(light, on && !g.Setup.Peace ? 1 : 0, dt * (on ? 3 : 6)); if (light <= 0) { if (Visible) { Visible = false; strip.ClearSurfaces(); } next = 0; return; }
        if ((next -= dt) <= 0) { next = 0.1f; /* the same rule by which the monsters see: cars, hedges and closed fences too (core/Modes/Sight.cs) */ var s = g.Sight; s.Round(at.X, at.Z, Shelter.Reach); bool Street(float x, float y, float z) => s.Inside(x, y - 0.25f /* two of head, chest and hips */, z); found = Shelter.Look((x, y, z) => g.Cover.Solid(x, y, z) || Street(x, y, z), (x, y, z) => Street(x, y, z) || maker != null && maker.Solid(x, y, z) && !maker.Solid2(x, y, z), at.X, at.Y, at.Z, feet); }
        floor = at.Y; strip.ClearSurfaces(); Visible = false; if (found == 0) return; bool begun = false;
        for (int i = 0; i < feet.Length; i++) { ref readonly var f = ref feet[i]; if (!f.There) continue; var l = feet[(i + feet.Length - 1) % feet.Length]; var r = feet[(i + 1) % feet.Length]; if (!Joined(l, f)) l = f; if (!Joined(f, r)) r = f; var n = new Vector3(l.Z - r.Z, 0, r.X - l.X); if (n.Dot(new Vector3(at.X - f.X, 0, at.Z - f.Z)) < 0) n = -n; outward[i] = n.LengthSquared() > 1e-6f ? n.Normalized() : new Vector3(at.X - f.X, 0, at.Z - f.Z).Normalized(); }
        for (int i = 0; i < feet.Length; i++)
        {
            int j = (i + 1) % feet.Length; if (!Joined(feet[i], feet[j])) continue; if (!begun) { begun = true; strip.SurfaceBegin(Mesh.PrimitiveType.Triangles); }
            var (a0, a1, a2, ac) = Edge(i); var (b0, b1, b2, bc) = Edge(j); Band(a0, ac, b0, bc, a1, b1); Band(a0, ac, b0, bc, a2, b2);
        }
        if (begun) { strip.SurfaceEnd(); Visible = true; }
        void One(Vector3 v, Color c) { strip.SurfaceSetColor(c); strip.SurfaceAddVertex(v); }
        /* bright along the foot, gone a little way up the wall and a little way out on the ground */
        void Band(Vector3 p, Color pc, Vector3 q, Color qc, Vector3 pe, Vector3 qe) { var none = new Color(Tone, 0); One(p, pc); One(q, qc); One(qe, none); One(p, pc); One(qe, none); One(pe, none); }
        static bool Joined(Shelter.Foot a, Shelter.Foot b) => a.There && b.There && (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z) < 2.2f;
        Vector3 Spot(int i, float before) { var p = new Vector3(feet[i].X, 0, feet[i].Z) + outward[i] * before; p.Y = MathF.Max(ground(p.X, p.Z), at.Y - 0.3f) + 0.06f; return p; }
        (Vector3, Vector3, Vector3, Color) Edge(int i) { /* some way before the wall: fronts jut out */ var f = feet[i]; var p = Spot(i, 0.15f); int n = feet.Length; bool l = Joined(feet[(i + n - 1) % n], f), r = Joined(f, feet[(i + 1) % n]); float end = l && r ? 1 : Joined(l ? feet[(i + n - 1) % n] : feet[(i + 1) % n], l ? feet[(i + n - 2) % n] : feet[(i + 2) % n]) ? 0 : 0.4f; /* it fades out at its ends */ return (p, p + Vector3.Up * 0.4f, Spot(i, 0.6f), new Color(Tone, 0.34f * end * light * f.Sure * MathF.Min(1, 1.6f * (1 - f.Far / Shelter.Reach)))); }
    }
}
