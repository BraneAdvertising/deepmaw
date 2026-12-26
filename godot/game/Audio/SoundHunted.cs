using System;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Survival with a player as the monster (Hunted). The person on foot has only the ears: steps, roars and havoc carry honestly (core/Sound/Afoot.cs), and the music keeps out of their way until one is seen. Then strings jump in and a tension builds: a drone, short bows, a trembling cluster, the heart (Lives). For the player who is the monster a mood of the own, lower and slower.
/// Called every picture: Hunted(...) by the person, Hunts(...) by the monster's player. The pack hunted is tools/port/sound/hunted.py.</summary>
public partial class SoundView
{
    /// <summary>A person on foot listens, not a monster.</summary>
    bool OnFoot => hero == null && ListenerR > 0; Fear fear, prey; float quiet, quietTo; int stings, asked = -9; /// <summary>0..1, for tests and for pictures.</summary>
    public float Tension => MathF.Max(fear.Now, prey.Now);
    /// <summary>seen: is this person in plain sight of the monster. metres is not used on purpose: strings, heart and cluster follow the time in sight alone, for the music must not tell how near it is; that is for the steps. When this is asked, Chased is not needed; Lives brings the breath, its heart is silent here (it told the distance).</summary>
    public void Hunted(bool seen, float metres, bool alive = true)
    {
        asked = preyed = frame; quietTo = 14; if (!alive) { fear = default; return; } switch (fear.Step(MathF.Min(0.1f, (float)GetProcessDeltaTime()), seen, Fear.Unknown)) { case 2: Sound1("chase.sting", -17, 3, stings++); break; case 1: Sound1("chase.swell", -25, 0, stings++); break; }
        Layers3("chase", fear.Now, -31, -26, -30);
        if (fear.Now > 0.03f) Hold("heart", 1, -30 + 5 * fear.Now + Mathf.LinearToDb(MathF.Min(1, 3 * fear.Now)), null, 1, 0.85f + 0.55f * fear.Now, "Air");
    }
    /// <summary>For the monster's player: the best glow on the screen, 0..1, and how far away that one is.</summary>
    public void Hunts(float glow, float metres)
    {
        asked = frame; quietTo = 5; if (prey.Step(MathF.Min(0.1f, (float)GetProcessDeltaTime()), glow > 0.5f, metres) > 0 && now - scented > 6) { scented = now; Sound1("prey.scent", -22, 2, stings++); }
        float a = MathF.Max(0.12f, prey.Now); Hold("prey.low", 0, -35 + 6 * a, null, 1, 1, "Air"); Hold("prey.drum", 0, prey.Now < 0.25f ? -64 : -32 + 8 * prey.Now, null, 1, 1, "Air");
    }
    /// <summary>A person is hunted by a player: nothing in the music may follow the distance.</summary>
    bool Blind => OnFoot && preyed >= frame - 2; int preyed = -9;
    /// <summary>Tests: the loudness of everything that is music or heart, in whole dB.</summary>
    public string MusicNow() { var b = new System.Text.StringBuilder(); foreach (var (k, h) in held) if (k.Item1 is "heart" || k.Item1.StartsWith("chase.") || k.Item1.StartsWith("prey.")) b.Append(k.Item1).Append(' ').Append(MathF.Round(h.Want + h.M)).Append(' '); return b.ToString(); }
    float scented = -99;
    /// <summary>All three begin together, or they would not keep the same beat; what is not wanted yet runs along unheard.</summary>
    void Layers3(string of, float t, float low, float pulse, float high)
    {
        if (t < 0.02f) return; float At(float full, float from, float to) => MathF.Max(-64, full + Mathf.LinearToDb(MathF.Max(1e-3f, Num01(from, to, t)))); Hold(of + ".low", 0, At(low, 0, 0.3f), null, 1, 1, "Air"); Hold(of + ".pulse", 0, At(pulse, 0.28f, 0.62f), null, 1, 1, "Air"); Hold(of + ".high", 0, At(high, 0.6f, 1), null, 1, 1, "Air");
        static float Num01(float a, float b, float v) => Core.Num.Smooth(a, b, v);
    }
    /// <summary>The own pieces of the hunt stand in for the score, and while nobody is seen there is next to none: the steps lead.</summary>
    float HuntQuiet(float dt) { if (asked < frame - 2) quietTo = 0; quiet = Mathf.MoveToward(quiet, quietTo, dt * 10); return quiet; }

    // ---- the monster's step to one on foot ----
    /// <summary>After the step itself: windows beside the ear on the side it comes from, and far away the streets that answer.</summary>
    void Around_(Monster m, Vector3 at, float vol)
    {
        var way = at - ear; way.Y = 0; float d = way.Length(); if (d < 1) return; way /= d; float rattle = Afoot.Rattle(m.R, d) * (0.3f + 0.7f * Around.Town);
        if (rattle > 0.05f) { var side = way.Rotated(Vector3.Up, 0.5f * (GD.Randf() - 0.5f)); After(panes, ear + 5 * side + Vector3.Up, 12, Late(m.R, at) + 0.03f, 1.1f * vol * rattle); }
        float echo = Afoot.Echo(d) * Around.Town; if (echo > 0.05f) echoes.Add((step[(int)m.Species], ear + way.Rotated(Vector3.Up, GD.Randf() < 0.5f ? 0.45f : -0.45f) * MathF.Max(150, d), m.R, now + Late(m.R, at) + Afoot.EchoAfter(d), vol * echo));
    }
    readonly System.Collections.Generic.List<(Cue Cue, Vector3 At, float R, float When, float Vol)> echoes = new();
    float Late(float r, Vector3 at) => Afoot.Late(r, at.DistanceTo(ear), arm, ListenerR) + reacts;
    void Echoes() { for (int i = echoes.Count - 1; i >= 0; i--) if (now >= echoes[i].When) { var e = echoes[i]; echoes.RemoveAt(i); float was = e.Cue.Last; e.Cue.Last = -9; Play(e.Cue, e.At, e.R, e.Vol); e.Cue.Last = was; } }
}
