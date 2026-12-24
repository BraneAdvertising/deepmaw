using System;

namespace Deepmaw.Core.Sound;

/// <summary>Things that break all at once (web: js/crush.js). A held heat ray reports ten to forty broken things a second. While little breaks each one is heard; the more it is, the fewer are played
/// singly and the rest becomes one roar, whose strength is Strength and whose place is X, Y, Z. Under a ray close by four small sounds a second are the most.</summary>
public sealed class Rubble
{
    public float Strength, Glass, X, Y, Z; float heat, lastAny = -9, near; readonly float[] last = new float[64]; Rng rng = new(7);
    public Rubble() { Array.Fill(last, -9f); }
    /// <summary>True: play it as a sound of its own. weight: how much stone moves (a pane 0.35, a room 1, a falling house 2.5); gapFew, gapMany: seconds between two of its name; big: an event on top (a floor gives way).</summary>
    public bool Alone(int name, float now, float weight, float gain, float gapFew, float gapMany, bool rayNear, int playing, bool big, float x, float y, float z, bool glass = false)
    {
        heat = MathF.Min(6, heat + weight * gain);
        if (gain > 0.02f)
        {
            float k = Strength < 0.05f ? 1 : Math.Clamp(0.4f * gain / MathF.Max(0.05f, near), 0.02f, 0.6f); near = MathF.Max(gain, near * 0.97f);
            X += (x - X) * k; Y += (y - Y) * k; Z += (z - Z) * k; Strength = MathF.Min(6, Strength + weight); if (glass) Glass = MathF.Min(3, Glass + 2 * weight);
        }
        float m = Num.Smooth(0.5f, 3, heat), gap = (gapFew + (gapMany - gapFew) * m) * rng.Range(0.7f, 1.3f); bool storm = m > 0.6f || rayNear;
        if (storm && playing >= (big ? Places.ForBreaking : 3)) return false;
        name &= 63; if (now - last[name] < gap) return false;
        if (storm && !big) { if (now - lastAny < 0.24f) return false; lastAny = now; }
        last[name] = now; return true;
    }
    public void Step(float dt, bool rayNear) { float f = MathF.Exp(-dt / (rayNear ? 0.8f : 0.45f)); heat *= f; Strength *= f; Glass *= MathF.Exp(-dt / 0.8f); }
    /// <summary>0..1.2: level of the roar.</summary>
    public float Level => Strength < 0.03f ? 0 : MathF.Pow(Math.Clamp(Strength / 3, 0, 1.3f), 0.7f);
}
