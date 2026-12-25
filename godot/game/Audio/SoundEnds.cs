using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>How a match begins and ends: monsters that wade out of the sea, the winner's bones, swallow and held low note, and the way of the star. The recordings: free.py ends.</summary>
public partial class SoundView
{
    Cue wetsand, runoff, vanish; readonly Monster[] coming = new Monster[64]; readonly int[] cameAt = new int[64]; readonly float[] outAt = new float[64], deepest = new float[64]; readonly bool[] sandy = new bool[64];
    void Ends(SoundBank b) { wetsand = b.Cue("wetsand", pri: 5, carry: 2.2f, gap: 0.2f); wetsand.Heavy = 0.6f; runoff = b.Cue("runoff", pri: 3, carry: 1.3f, gap: 0.5f); vanish = b.Cue("gone", Core.Sound.Kin.Always, 9, gap: 9); Array.Fill(outAt, -99f); Array.Fill(cameAt, -9); }

    /// <summary>Every picture while the picture has it come ashore (core/Body/Entrance.cs): the body the eye sees, not the one of the rules.</summary>
    public void Comes(Monster seen) { if (seen == null) return; int i = seen.Id & 63; coming[i] = seen; cameAt[i] = frame; }
    /// <summary>The body that is seen: at the start of a match another one than that of the rules.</summary>
    Monster Seen(Monster m) => m != null && cameAt[m.Id & 63] >= frame - 2 ? coming[m.Id & 63] : m;

    /// <summary>Whoever wades: the sea breaks on it; whoever steps out of it drips, and its first foot sinks into the sand.</summary>
    void Wading(float dt)
    {
        if (Around.Space) return; foreach (var q in world.Monsters)
        {
            if (!q.Alive) continue; var m = Seen(q); int i = m.Id & 63; float d = m.Depth / MathF.Max(0.05f, m.R); if (d > 0.1f) { deepest[i] = MathF.Max(deepest[i], d); sandy[i] = false; } var at = new Vector3(m.X, m.Y + MathF.Min(m.Depth, m.R), m.Z);
            float fast = Num.Clamp01(MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz) / MathF.Max(0.05f, 0.7f * Growth.Speed(m.R))), w = Num.Smooth(0.03f, 0.3f, d) * (1 - Num.Smooth(1.3f, 1.9f, d)) * (0.15f + 0.85f * fast); if (w > 0.05f && !m.Air && HeardAt(at, 1.6f, m.R).Gain > 0.05f) Hold("breakers", m.Id, -20 + Mathf.LinearToDb(w), at, 1.6f, Mathf.Lerp(1.3f, 0.5f, Core.Sound.Hearing.Of(m.R)), "Near", m.R);
            if (d < 0.05f && deepest[i] > 0.14f && !m.Air) { if (now - outAt[i] > 6) { outAt[i] = now; Play(pour, V(m), m.R, 0.5f + 0.3f * Num.Smooth(0.1f, 0.9f, deepest[i])); Play(runoff, V(m), m.R, 0.5f); } deepest[i] = 0; }
        }
    }
    /// <summary>True: it was the first step on land after the water, and is heard as that.</summary>
    bool FirstFoot(Monster m, Vector3 at) { int i = m.Id & 63; if (sandy[i] || now - outAt[i] > 3) return false; sandy[i] = true; return Play(wetsand, at, m.R); }
    /// <summary>A roar on the beach, and what the houses give back of it: twice, dull and from the town.</summary>
    public void Greets(Monster m)
    {
        if (m == null) return; Roar(m); if (world.Town == null || HeardAt(V(m), 1.8f, m.R).Gain < 0.12f) return; var c = roar[(int)m.Species]; float big = Core.Sound.Hearing.Of(m.R); var to = new Vector3(-m.X, 0, -m.Z).Normalized();
        for (int k = 0; k < 2; k++) { if (c.Pick(big, out float speed) is not { } t) return; Send(new Later { Cue = c, Take = t, At = ear + (6 + 4 * k) * to + (k == 0 ? 3 : -3) * new Vector3(to.Z, 0, -to.X), When = now + 0.75f + 0.55f * k + 0.5f * big, Db = c.LevelAt(big) - t.M - 13 - 5 * k, Speed = speed * 0.97f, Bus = k == 0 ? "Mid" : "Far", Kin = Core.Sound.Kin.Body, Score = 1, On = true }, 1); }
    }

    // ------------------------------------------------------------------ the end
    float ending = -1; AudioStreamPlayer held7;
    /// <summary>The match is over and is looked at for a moment: who is before the camera, and has the player won? After that everything but the held note goes silent.</summary>
    public void Closes(Monster star, bool won, bool swallowed)
    {
        if (ending >= 0 || hit == null) return; ending = now; if (swallowed && star != null) { Play(bones, V(star), star.R, 1.1f); After(gulp, V(star), star.R, 0.45f, 1); }   /* the swallow itself comes with the death; then it roars (KaijuView.Finale) */
        /* the held notes are in the keys of the new music; with the owner's tracks the end sounds as in the web version */ if (Bank.One(Bank.NewMusic ? $"end.{Score.Playing}.{(won ? "won" : "lost")}" : won ? "win" : "lose") is { } t) { held7 = new AudioStreamPlayer { Stream = t.Stream, Bus = "Music", VolumeDb = -21 - t.M, ProcessMode = ProcessModeEnum.Always }; AddChild(held7); held7.Play(); Heard(won ? "end.won" : "end.lost", -21); }
    }
    void After(Cue c, Vector3 at, float r, float after, float vol) { float big = Core.Sound.Hearing.Of(r); if (c.Pick(big, out float speed) is not { } t) return; var h = HeardAt(at, c.Carry, r); if (h.Gain * vol > 0.004f) Send(new Later { Cue = c, Take = t, At = at, When = now + after, Db = c.LevelAt(big) - t.M + Mathf.LinearToDb(h.Gain * vol), Speed = speed, Bus = Band(h.Cutoff), Kin = c.Kin, Score = c.Pri, On = true }, after); }
    /// <summary>0 while the match runs, 1 when the picture of its end is over: music and world fade under the held note.</summary>
    float Leaving => ending < 0 ? 0 : Num.Smooth(1.6f, 3.5f, now - ending);

    float nova = -1; bool lastBreath;
    /// <summary>core/Scale/Finale.cs: it catches fire, bursts, a hole is left, and everything falls in.</summary>
    bool Star()
    {
        if (world.Match?.Finale is not { } f) return false; float t = f.T; if (t < Finale.Star) Hold("ignite", 0, -30 + 13 * Num.Smooth(0, Finale.Star, t), null, 1, 0.8f + 0.5f * Num.Smooth(2, Finale.Star, t), "Air"); if (t >= Finale.Star && nova < 0) { nova = now; Say(nuke, 1.1f); }
        if (t > Finale.Star + 0.8f && t < Finale.Over) Hold("hole", 0, -27 + 9 * Num.Smooth(Finale.Burst, Finale.Falls, t), null, 1, Mathf.Lerp(1.15f, 0.7f, Num.Smooth(Finale.Burst, Finale.Falls, t)), "Air"); if (t > Finale.Falls - 3.4f && !lastBreath) { lastBreath = true; Say(vanish); } return t > Finale.Burst;
    }
}
