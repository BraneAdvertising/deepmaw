using System;
using Making;

namespace Deepmaw;

/// <summary>Things only for the judge of the workshop (tools/make): six simple ones that everybody knows, and things broken on purpose. If the judge does not name the first and names the second, its word is worth nothing. Never in the game.</summary>
public static class MakeControls
{
    static V P(float x, float y, float z) => new(x, y, z);
    public static void Fill()
    {
        Recipes.Add("control table", b => { b.Box("top", "wood", P(1.6f, 0.04f, 0.85f), P(0, 0.74f, 0)); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box("leg", "wood", P(0.07f, 0.725f, 0.07f), P(0.72f * x, 0.3625f, 0.35f * z)); });
        Recipes.Add("control ladder", b => { foreach (int x in new[] { -1, 1 }) b.Bar("side", "wood", P(0.2f * x, 0, 0.35f), P(0.2f * x, 2.9f, -0.35f), 0.025f); for (int i = 0; i < 9; i++) { float t = (i + 0.7f) / 9.4f; b.Bar("rung", "wood", P(-0.2f, 2.9f * t, 0.35f - 0.7f * t), P(0.2f, 2.9f * t, 0.35f - 0.7f * t), 0.016f); } });
        Recipes.Add("control snowman", b =>
        {
            void Ball(float y, float r) { var l = new (float, float)[13]; for (int i = 0; i < 13; i++) { float a = -MathF.PI / 2 + MathF.PI * i / 12; l[i] = (MathF.Max(0.001f, r * MathF.Cos(a)), r * MathF.Sin(a)); } b.Turn("ball", "plastic", P(0, y, 0), l, 24, 0xf2f5f8); }
            Ball(0.42f, 0.45f); Ball(1.05f, 0.33f); Ball(1.53f, 0.22f); b.Bar("nose", "wood", P(0, 1.53f, 0.2f), P(0, 1.51f, 0.42f), 0.025f, 0xe07018); foreach (int x in new[] { -1, 1 }) { b.Box("eye", "stone", P(0.04f, 0.04f, 0.04f), P(0.075f * x, 1.6f, 0.195f), 0.01f, 0x101010); b.Bar("arm", "wood", P(0.28f * x, 1.12f, 0), P(0.75f * x, 1.4f, 0.05f), 0.014f, 0x4a3020); }
            for (int i = 0; i < 3; i++) b.Box("button", "stone", P(0.045f, 0.045f, 0.04f), P(0, 0.92f + 0.12f * i, 0.315f), 0.01f, 0x101010); b.Turn("brim", "cloth", P(0, 1.71f, 0), new[] { (0.24f, 0f), (0.24f, 0.02f), (0.15f, 0.021f), (0.15f, 0.26f), (0.001f, 0.26f) }, 24, 0x15161a);
        });
        Recipes.Add("control hammer", b => { b.Bar("handle", "wood", P(-0.17f, 0.018f, 0), P(0.13f, 0.018f, 0), 0.014f); b.Box("head", "steel", P(0.034f, 0.034f, 0.1f), P(0.13f, 0.018f, 0.01f), 0.004f); b.Bar("face", "steel", P(0.13f, 0.018f, 0.055f), P(0.13f, 0.018f, 0.085f), 0.02f); b.Box("claw", "steel", P(0.03f, 0.012f, 0.06f), P(0.13f, 0.016f, -0.065f), 0.002f); });
        Recipes.Add("control mug", b => { b.Turn("cup", "plastic", P(0, 0, 0), new[] { (0.036f, 0f), (0.041f, 0.004f), (0.041f, 0.095f), (0.037f, 0.095f), (0.036f, 0.008f), (0.001f, 0.008f) }, 28, 0x2f6ea8); b.Pipe("ear", "plastic", new[] { P(0.039f, 0.08f, 0), P(0.06f, 0.078f, 0), P(0.072f, 0.06f, 0), P(0.07f, 0.038f, 0), P(0.056f, 0.022f, 0), P(0.039f, 0.02f, 0) }, 0.005f, 0x2f6ea8); });
        Recipes.Add("control mushroom", b => { b.Turn("stem", "plastic", P(0, 0, 0), new[] { (0.022f, 0f), (0.018f, 0.02f), (0.014f, 0.11f) }, 18, 0xeee6d2); b.Turn("cap", "plastic", P(0, 0.1f, 0), new[] { (0.014f, 0f), (0.062f, -0.006f), (0.066f, 0.004f), (0.055f, 0.03f), (0.034f, 0.048f), (0.001f, 0.055f) }, 24, 0xc22a1e); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 0.018f + 0.004f * i; b.Box("dot", "plastic", P(0.011f, 0.004f, 0.011f), P(r * MathF.Cos(a), 0.152f - 14f * r * r * 0.62f, r * MathF.Sin(a)), 0.0015f, 0xf4f0e6); } });
    }
    /// <summary>The same parts, each thrown to another place and turned any way.</summary>
    public static void Break(Making.Thing t, uint seed) { var d = new Dice(seed); V lo = t.Low, hi = t.High; foreach (var p in t.Parts) { V at = P(d.Range(lo.X, hi.X), d.Range(lo.Y + 0.1f * (hi.Y - lo.Y), hi.Y), d.Range(lo.Z, hi.Z)); var turn = Pose.To(V.Zero, d.Range(0, 6.28f), d.Range(-1.5f, 1.5f), d.Range(-1.5f, 1.5f)); p.Pose = new Pose(turn.Right, turn.Up, turn.Ahead, at - turn.Way(p.Middle)); } }
}
