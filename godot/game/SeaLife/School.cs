using System;
using Godot;

namespace Deepmaw.SeaModels;

/// <summary>A school of one kind of fish in one draw call. Every fish keeps its own place in a cloud that stretches, turns and folds; the cloud splits round a hunter, bunches up when it is near, and closes again behind it. O(n) a frame, no neighbours searched.</summary>
public partial class School : MultiMeshInstance3D
{
    public string Kind = "sardine"; public int Count = 300; public float Radius = 3, Speed = 1.2f, Beat = 1.6f, FishScale = 1;
    /// <summary>Where the hunter is, and how far it scares them; null: at ease.</summary>
    public Vector3? Hunter; public float Fear = 5;
    /// <summary>The point the school swims after.</summary>
    public Vector3 Goal; public bool Wander = true;
    Vector3[] slot, pos, vel; float[] rnd; Mesh[] mesh = new Mesh[3]; ShaderMaterial[] mat = new ShaderMaterial[3]; float length = .2f, t, tight = 1; Vector3 centre, way = Vector3.Forward; int level = -1; uint seed = 7;

    public override void _Ready()
    {
        var g = SeaAnimal.Scene(Kind).Instantiate<Node3D>(); var l = SeaAnimal.Levels(g); length = l[0].Mesh.GetAabb().Size.Z;
        for (int i = 0; i < 3; i++) { mesh[i] = l[i].Mesh; mat[i] = SeaAnimal.Shaded(l[i], "swim"); mat[i].SetShaderParameter("body", length); }
        g.QueueFree(); var r = new Random((int)seed); slot = new Vector3[Count]; pos = new Vector3[Count]; vel = new Vector3[Count]; rnd = new float[Count]; centre = Goal = Position; Position = Vector3.Zero;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh[1], InstanceCount = Count };
        for (int i = 0; i < Count; i++)
        {
            Vector3 p; do p = new Vector3(r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1, r.NextSingle() * 2 - 1); while (p.LengthSquared() > 1);
            slot[i] = p * new Vector3(1, .55f, 1.7f); pos[i] = centre + slot[i] * Radius; rnd[i] = r.NextSingle(); vel[i] = way * Speed;
            Multimesh.SetInstanceCustomData(i, new Color(r.NextSingle(), Beat * (.85f + .3f * rnd[i]), .9f + .4f * r.NextSingle(), .3f + .4f * r.NextSingle()));
        }
        CustomAabb = new Aabb(Vector3.One * -4000, Vector3.One * 8000); Step(.02f);
    }

    public override void _Process(double dt) => Step(Mathf.Min((float)dt, .05f));

    public void Step(float dt)
    {
        t += dt; if (Wander) Goal = centre + new Vector3(Mathf.Sin(t * .11f + 1), .25f * Mathf.Sin(t * .23f), Mathf.Cos(t * .13f)) * 20;
        bool scared = Hunter is Vector3 h0 && h0.DistanceTo(centre) < Fear + Radius * 2; tight = Mathf.Lerp(tight, scared ? .62f : 1, 1 - Mathf.Exp(-dt * 1.4f));
        var d = Goal - centre; if (scared) d = d.Normalized() * 4 + (centre - Hunter.Value).Normalized() * 14; if (d.LengthSquared() > .01f) way = way.Slerp(d.Normalized(), 1 - Mathf.Exp(-dt * (scared ? 1.6f : .5f))).Normalized();
        float sp = Speed * (scared ? 2.2f : 1); centre += way * sp * dt; var turn = Basis.LookingAt(way, Mathf.Abs(way.Y) > .95f ? Vector3.Right : Vector3.Up); float k = 1 - Mathf.Exp(-dt * 2.4f), scale = FishScale;
        var cam = GetViewport()?.GetCamera3D(); int lv = 1; if (cam != null) { float q = cam.GlobalPosition.DistanceTo(centre) / (length * scale); lv = q < 14 ? 0 : q < 45 ? 1 : 2; } if (lv != level) { level = lv; Multimesh.Mesh = mesh[lv]; MaterialOverride = mat[lv]; }
        for (int i = 0; i < Count; i++)
        {
            var s = slot[i]; float w = t * .5f + s.Z * 2.1f; var fold = new Vector3(Mathf.Sin(w) * .35f + Mathf.Sin(t * .31f + i) * .10f, Mathf.Sin(w * .8f + 1.7f) * .28f + Mathf.Sin(t * .37f + i * 1.7f) * .06f, Mathf.Sin(t * .27f + i * 2.3f) * .12f);
            var want = (centre + turn * ((s + fold) * Radius * tight) - pos[i]) * 1.1f + way * sp;
            if (Hunter is Vector3 h) { var a = pos[i] - h; float q = a.Length(); if (q < Fear) want += a / (q + .01f) * (1 - q / Fear) * Speed * 9; }
            vel[i] = vel[i].Lerp(want.LimitLength(sp * 3.2f), k * (.7f + .6f * rnd[i])); pos[i] += vel[i] * dt; var v = vel[i]; if (v.LengthSquared() < 1e-6f) v = way; v = new Vector3(v.X, v.Y * .7f, v.Z);
            Multimesh.SetInstanceTransform(i, new Transform3D(Basis.LookingAt(v, Mathf.Abs(v.Normalized().Y) > .95f ? Vector3.Right : Vector3.Up).Scaled(Vector3.One * scale * (.85f + .3f * rnd[i])), pos[i]));
        }
    }
}
