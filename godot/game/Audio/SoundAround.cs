using System;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What lies round a sound and gives it place and weight (pack around): a house that falls in layers from near to far, the ground under a step, what a blow meets, the beach and the town where they are, the inside of whoever swallowed one.</summary>
public partial class SoundView
{
    Cue fallBody, fallFar, grit, dust, crackGround, panes, flesh, iron, underBlast, underFall; float gritAt = -9, insideAt = -99;
    void Nearby(SoundBank b)
    {
        fallBody = b.Cue("fall.body", pri: 3.2f, carry: 2.2f, gap: 2.2f); fallFar = b.Cue("fall.far", pri: 2, carry: 5, gap: 3.5f); grit = b.Cue("fall.grit", pri: 2, carry: 1, gap: 0.25f); dust = b.Cue("fall.dust", pri: 1.8f, carry: 1.4f, gap: 3); crackGround = b.Cue("crack", pri: 2.6f, carry: 1.4f, gap: 0.12f); panes = b.Cue("panes", pri: 1.2f, carry: 1, gap: 0.3f);
        flesh = b.Cue("flesh", pri: 4, carry: 1.3f, gap: 0.08f); iron = b.Cue("iron", pri: 4, carry: 1.4f, gap: 0.08f); underBlast = b.Cue("under.blast", pri: 5, carry: 3, gap: 0.15f); underFall = b.Cue("under.fall", pri: 3, carry: 3, gap: 0.6f); fallBody.Heavy = 0.25f; flesh.Heavy = iron.Heavy = 0.3f;
    }

    // ---- a house comes down ----
    /// <summary>Beside the crash itself (the owner's): its timber and walls; near by the air it pushes, dust, and stones that patter down round the ear for seconds; far away nothing of that, only a long low roll that comes late.</summary>
    void Layers(Vector3 at, float r, float vol)
    {
        if (Around.Space) return; if (Around.Under) { Play(underFall, at, r, vol); return; } var h = HeardAt(at, 2.6f, r); if (h.Gain <= 0 && h.Far > 26) return; float near = 1 - Num.Smooth(1.3f, 3.6f, h.Far), far = Num.Smooth(2.2f, 5.5f, h.Far), big = MathF.Min(1, r / MathF.Max(0.3f, hero?.R ?? 1));
        Play(fallBody, at, r, 0.8f * vol); if (far > 0.05f) Play(fallFar, at, r, vol * far); if (near < 0.05f) return; Play(dust, at, r, vol * near);
        if (now < gritAt) return; gritAt = now + 3; for (int i = 0; i < 2; i++) { float a = GD.Randf() * MathF.Tau; After(grit, ear + arm * (0.35f + 0.5f * GD.Randf()) * new Vector3(MathF.Cos(a), 0.1f, MathF.Sin(a)), hero?.R ?? 1, 0.45f + 1.1f * i + 0.5f * GD.Randf(), vol * near * (0.35f + 0.65f * big) * (i == 0 ? 1 : 0.65f)); }
    }

    // ---- a step ----
    /// <summary>How much of the weight comes back from the ground: sand swallows it, stone gives it back.</summary>
    static float Firm(Ground g) => g switch { Ground.Sand => 0.68f, Ground.Grass => 0.9f, Ground.Rubble => 1, Ground.Shallow => 0.85f, _ => 1.12f };
    /// <summary>Under a giant the pavement breaks and the windows round about tremble.</summary>
    void Heavy(Ground g, Vector3 at, float r, float vol)
    {
        if (g is not (Ground.Street or Ground.Wet) || r < 2.2f) return; float w = Num.Smooth(2.2f, 9, r); Play(crackGround, at, r, vol * (0.35f + 0.65f * w)); if (!OnFoot /* SoundHunted.cs */ && Around.Town > 0.15f && r > 4 && GD.Randf() < 0.6f) { float a = GD.Randf() * MathF.Tau; Play(panes, at + 1.6f * r * new Vector3(MathF.Cos(a), 0.6f, MathF.Sin(a)), r, vol * Num.Smooth(4, 12, r)); }
    }

    // ---- a blow ----
    /// <summary>What it meets: plates ring, hide gives. The heavier the one who strikes beside the one who is struck, the harder.</summary>
    void Meets(Monster from, Monster hurt, Vector3 at, float vol = 1) { if (hurt == null) return; float w = Math.Clamp(0.62f + 0.38f * (from?.R ?? hurt.R) / MathF.Max(0.05f, hurt.R), 0.62f, 1.15f); Play(hurt.Species == Species.Ferrox ? iron : flesh, at, hurt.R, vol * w); }

    // ---- where things are ----
    /// <summary>The beach lies where it lies, near and far; the town is heard from its own side by one who stands outside.</summary>
    void Surroundings(float dry, Func<float, float, float> level)
    {
        if (world == null) return; var A = Around; var from = new Vector3(ear.X, 0, ear.Z); float l = from.Length(); if (l < 1) return; var out_ = from / l; float inland = world.Island.Inland(ear.X, ear.Z); if (inland < -1e4f) return; bool sea = inland < 0; var beach = sea ? -out_ : out_; var side = new Vector3(-out_.Z, 0, out_.X); float d = MathF.Abs(inland), small = 1 - Num.Smooth(8, 60, hero?.R ?? 1);
        float close = dry * (1 - Num.Smooth(12, 75, d)) * (1 - A.High) * (0.4f + 0.6f * small), off = dry * (1 - Num.Smooth(60, 420, d)) * (1 - 0.5f * A.High);
        Hold("surf.near", 0, level(-34 + 6 * A.Gale, close), ear + 0.85f * arm * (beach + 0.35f * side).Normalized(), 1, 1, "Air"); Hold("surf.far", 0, level(-37 + 7 * A.Gale, off), ear + 0.95f * arm * (beach - 0.6f * side).Normalized(), 1, 1, "Air");
        float outside = dry * (1 - Num.Smooth(0.1f, 0.5f, A.Town)) * (world.Town == null ? 0 : 1 - Num.Smooth(500, 1400, l)); Hold("city", 1, level(-42, outside), ear - 0.95f * arm * out_, 1, 0.92f, "Air");
    }

    // ---- swallowed ----
    /// <summary>The hero went down a throat: for two seconds one hears it from inside, everything outside through its walls; then the picture is outside again, and so is the ear.</summary>
    void Swallowed() { insideAt = now + 0.35f; }
    float Inside => insideAt < 0 || now < insideAt ? 0 : (hero is { Alive: true } ? 0 : 1) * Num.Smooth(0, 0.35f, now - insideAt) * (1 - Num.Smooth(2.4f, 3.8f, now - insideAt));
    void Belly() { float w = Inside; Mix.Inside = w; if (w > 0.02f) Hold("belly", 0, -19 + Mathf.LinearToDb(w), null, 1, Mathf.Lerp(1.15f, 0.8f, Hearing.Of(hero?.R ?? 1)), "Effects"); }
}
