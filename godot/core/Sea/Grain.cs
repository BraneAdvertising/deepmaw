using System;

namespace Deepmaw.Core;

/// <summary>How large the patterns on the sea are that go by the size of the hero (docs/FEEDBACK37.md, 14). Dividing a place of the world by his radius stretches the pattern away from the middle of the world: at 3 km from there and three times the growth the sea ran past him at 100 m a second.
/// Here every pattern has one fixed size after the other, each twice the one before, and stays where it lies; the next one is faded in over it. shaders/sea/sea.gdshader, "grown".</summary>
public static class Grain
{
    /// <summary>From this part of the way to the next size on they are faded.</summary>
    public const float From = 0.4f, Middle = 1.4f;
    /// <summary>Metres, always Middle times a power of two; 0 to 1: how far it has gone over to twice that size. Between 0.7 and 1.6 R.</summary>
    public static (float Size, float Over) At(float r) { float l = MathF.Log2(MathF.Max(r, 0.4f)), o = MathF.Floor(l); return (Middle * MathF.Pow(2, o - 0.25f), Num.Smooth(From, 1, l - o)); }
}
