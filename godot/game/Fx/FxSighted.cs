using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// For the one who plays the monster: a person played by somebody else, whom it sees right now, stands in a faint red warmth. Who is seen, how strongly and who is aimed at is the game's to say (rules, net); here is only the look.
/// Call Sighted in every picture for everybody in sight; whoever is not named any more cools down within 0.3 seconds. Depth hides it behind whatever stands in front.
/// </summary>
public partial class Fx
{
    /// <summary>So many are drawn at once: the strongest.</summary>
    public const int MostSighted = 3; const float Cools = 0.3f;
    struct Sight { public int Who; public Vector3 Foot; public float Tall, Want, Now, Lock; public bool Locked, Called; public MeshInstance3D Node; public ShaderMaterial Mat; }
    readonly Sight[] sights = new Sight[MostSighted]; int sightWarm = 3;
    void MakeSights()
    {
        var sh = GD.Load<Shader>("res://shaders/fx/sighted.gdshader"); var noise = new NoiseTexture2D { Width = 128, Height = 128, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 17, Frequency = 0.03f, FractalOctaves = 3 } };
        for (int i = 0; i < sights.Length; i++) { var m = new ShaderMaterial { Shader = sh, RenderPriority = 1 }; m.SetShaderParameter(Names.Of("noise"), noise); sights[i] = new Sight { Who = -1, Mat = m, Node = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false } }; AddChild(sights[i].Node); }
    }
    /// <summary>person: any number that stays the same for that person; foot: where the feet are, in this picture; strength: 0 to 1, growing the longer the sight holds; locked: the aim is on this one; tall: metres, less when crouching.</summary>
    public void Sighted(int person, Vector3 foot, float strength, bool locked, float tall = 1.75f)
    {
        strength = Num.Clamp01(strength); int k = -1; for (int i = 0; i < sights.Length; i++) if (sights[i].Who == person) k = i; if (k < 0) { float least = strength; for (int i = 0; i < sights.Length; i++) { float has = sights[i].Who < 0 ? -1 : sights[i].Called ? sights[i].Want + (sights[i].Locked ? 1 : 0) : sights[i].Now - 0.5f; if (has < least + (locked ? 1 : 0) && (k < 0 || has < least)) { k = i; least = has; } } if (k < 0) return; sights[k].Now = sights[k].Lock = 0; sights[k].Who = person; }
        ref var s = ref sights[k]; s.Foot = foot; s.Tall = MathF.Max(0.4f, tall); s.Want = strength; s.Locked = locked; s.Called = true;
    }
    void Sights(Camera3D eye, float dt)
    {
        float open = 2 * MathF.Tan(0.5f * Mathf.DegToRad(eye.Fov)); for (int i = 0; i < sights.Length; i++)
        {
            ref var s = ref sights[i]; if (sightWarm > 0) { s.Node.Visible = true; s.Node.GlobalTransform = new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), lens + gaze * 3); continue; } if (s.Who < 0) continue;
            float to = s.Called ? s.Want : 0; s.Now = to > s.Now ? MathF.Min(to, s.Now + 1.6f * dt) : MathF.Max(to, s.Now - dt / Cools); s.Lock = Math.Clamp(s.Lock + (s.Called && s.Locked ? 3 : -1 / Cools) * dt, 0, 1); s.Called = false; if (s.Now <= 0) { s.Who = -1; s.Node.Visible = false; continue; }
            var mid = s.Foot + Vector3.Up * 0.5f * s.Tall; var way = mid - lens; float far = MathF.Max(0.1f, way.Length()); way /= far;
            /* the rim keeps some width in the picture: seen from a tower a man is ten points high and a rim of centimetres would be nothing */ float rim = MathF.Max(0.42f, 0.013f * open * far), high = s.Tall + 2 * rim; var up = (Vector3.Up - way * way.Y); up = up.LengthSquared() < 0.02f ? eye.GlobalBasis.Y : up.Normalized(); var right = way.Cross(up).Normalized();
            float behind = 0.35f + 0.10f * rim; var o = mid + way * behind; float grow = (far + behind) / far * high; s.Node.Visible = true; s.Node.GlobalTransform = new Transform3D(new Basis(right * grow, up * grow, right.Cross(up) * grow), o);
            var m = s.Mat; m.SetShaderParameter(Names.Of("strength"), s.Now); m.SetShaderParameter(Names.Of("locked"), s.Lock); m.SetShaderParameter(Names.Of("night"), Night); m.SetShaderParameter(Names.Of("t"), Calm < 1 ? 0.35f * glowT : glowT); m.SetShaderParameter(Names.Of("tall"), s.Tall / high);
        }
        if (sightWarm > 0 && --sightWarm == 0) foreach (var s in sights) s.Node.Visible = false;
    }
}
