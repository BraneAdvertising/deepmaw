using System;
using Godot;

namespace Deepmaw;

/// <summary>What a made thing gives off because its words told it to: a jet of water, steam, bubbles, glitter, snow, fire, notes. By what the object of the deed is made of or like, never by the phrase.</summary>
public partial class Fx
{
    public Vector3 Eye => lens;
    public enum Gift : byte { None, Water, Fire, Steam, Bubbles, Glitter, Snow, Notes, Dust, Light }
    /// <summary>The nearest of these for an object of a deed ("glitter", "soapy bubbles", "steam").</summary>
    public static Gift Like(string what) { if (string.IsNullOrEmpty(what)) return Gift.None; bool Has(params string[] l) { foreach (string q in l) if (what.Contains(q)) return true; return false; } return Has("water", "rain", "juice", "tea", "soda", "milk", "slime", "ink", "syrup") ? Gift.Water : Has("fire", "flame", "lava") ? Gift.Fire : Has("steam", "smoke", "fog", "mist", "cloud") ? Gift.Steam : Has("bubble", "foam", "soap") ? Gift.Bubbles : Has("glitter", "spark", "confetti", "star", "firework", "rainbow", "magic") ? Gift.Glitter : Has("snow", "ice", "frost") ? Gift.Snow : Has("music", "song", "note") ? Gift.Notes : Has("dust", "sand", "wind", "air") ? Gift.Dust : Has("light", "laser", "beam") ? Gift.Light : Gift.None; }
    /// <summary>Every picture in which it does it. at: its mouth; way: ahead; size: metres of the thing; into: 1 a jet, 0 all round it.</summary>
    /* the two jets of a pack on the back: thin and short, so that one still sees who flies */
    public void Jet(Vector3 at, Vector3 way, float dt)
    {
        float g = Ground(at.X, at.Z); for (int i = (int)(dt * 90 * (0.5f + 0.5f * Room) + U()); i > 0; i--) { float d = U(); Flash(at + way * (0.06f + 0.6f * d), 0.24f - 0.15f * d, 0.1f, 5); }
        if (U() < 20 * dt) Sparks.Add(at + way * 0.2f, way * R(5, 9) + new Vector3(N(), N(), N()) * 0.7f, R(0.15f, 0.35f), 0.012f, Ember, 6, 1, 0.5f, g + 0.02f, 0.04f); if (U() < 7 * dt) Smoke(at + way * 0.7f, way * 2.5f, 0.07f, 0.4f, 0.9f, Grey, 0.22f, 0.3f);
    }
    public void GiveOff(Gift what, Vector3 at, Vector3 way, float size, float dt, float into = 1)
    {
        float s = Math.Clamp(size, 0.4f, 4), k = MathF.Sqrt(s), g = Ground(at.X, at.Z); int N1(float a) => Math.Max(0, (int)(a * dt * 60 * Amount * (0.4f + 0.6f * Room) + U())); Vector3 Off(float a) => new Vector3(N(), N(), N()) * a; var up = Vector3.Up;
        switch (what)
        {
            case Gift.Water: for (int i = N1(9); i > 0; i--) { var v = (way * into + up * (0.55f + 0.5f * (1 - into)) + Off(0.10f + 0.25f * (1 - into))) * R(5.2f, 7) * k; Sparks.Add(at + Off(0.05f * s), v, R(0.7f, 1.3f), R(0.018f, 0.04f) * k, new Color(0.62f, 0.8f, 0.92f), 1.6f, 9.8f, 0.25f, g + 0.02f, 0.045f); } if (U() < 0.35f) Smoke(at + way * R(1, 3.5f) * k * into, (way * 2 * into + up * 0.4f) * k, 0.12f * k, 0.6f * k, 0.6f, White, 0.22f, 0, 0.2f, Pic.Wisp); break;
            case Gift.Fire: for (int i = N1(1.6f); i > 0; i--) { Flash(at + way * R(0.1f, 1.6f) * k * into + Off(0.08f * s), R(0.35f, 0.8f) * k, R(0.12f, 0.25f), 5); Sparks.Add(at, (way * into + up * 0.3f + Off(0.2f)) * R(4, 8) * k, R(0.3f, 0.7f), 0.02f * k, Ember, 7, 1, 0.5f, g + 0.02f, 0.04f); } if (U() < 0.3f) Smoke(at + way * 1.6f * k * into, (way * 1.5f * into + up) * k, 0.2f * k, 0.8f * k, 1, Grey, 0.35f, 0.8f); break;
            case Gift.Steam: for (int i = N1(0.35f); i > 0; i--) Smoke(at + Off(0.06f * s), (way * 0.8f * into + up * 1.1f + Off(0.15f)) * k, 0.16f * k, R(0.7f, 1.2f) * k, R(1.2f, 2.2f), White, 0.5f, 0.5f, 0.2f); break;
            case Gift.Bubbles: for (int i = N1(0.8f); i > 0; i--) Sparks.Add(at + Off(0.1f * s), (way * 0.9f * into + up * 0.6f + Off(0.45f)) * R(0.7f, 1.4f) * k, R(2, 4), R(0.05f, 0.14f) * k, new Color(0.75f, 0.95f, 1), 0.9f, -0.35f, 0.7f, g + 0.05f, 0.001f, 1.5f); break;
            case Gift.Glitter: for (int i = N1(6); i > 0; i--) { float h = U(); Sparks.Add(at + Off(0.08f * s), (way * into + up * 0.7f + Off(0.45f)) * R(1.6f, 4) * k, R(0.9f, 2), R(0.014f, 0.03f) * k, Color.FromHsv(h, 0.65f, 1), 2.6f, 2.2f, 1.6f, g + 0.02f, 0.004f, R(6, 14)); } break;
            case Gift.Snow: for (int i = N1(6); i > 0; i--) Sparks.Add(at + Off(0.1f * s), (way * into + up * 0.35f + Off(0.3f)) * R(2, 4.5f) * k, R(0.9f, 1.8f), R(0.02f, 0.045f) * k, White, 1.1f, 1.8f, 1.2f, g + 0.02f, 0.003f); break;
            case Gift.Notes: for (int i = N1(0.12f); i > 0; i--) Sparks.Add(at + Off(0.2f * s), (up + Off(0.5f)) * R(0.7f, 1.3f) * k, R(1, 1.8f), 0.06f * k, Color.FromHsv(U(), 0.5f, 1), 1.8f, -0.2f, 0.8f, -1e9f, 0.002f, 3); break;
            case Gift.Dust: for (int i = N1(0.7f); i > 0; i--) Smoke(at + way * 0.3f * s, (way * 4 * into + Off(0.5f)) * k, 0.15f * k, 0.9f * k, 0.7f, Tan, 0.18f, 0.1f, 0, Pic.Wisp); break;
            case Gift.Light: if (U() < 0.4f * dt * 60) Flash(at, 0.7f * k, 0.15f, 3); break;
        }
    }
}
