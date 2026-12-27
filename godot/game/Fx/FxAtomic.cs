using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

public partial class Fx
{
    public Look Sky;
    readonly Mushroom[] clouds = { new(), new(), new() };
    OmniLight3D glare;
    float glareT = 9, glareSlow = 1, glarePower;
    public float SinceBlast => glareT;
    (int Id, Vector3 To, float Left) stroke;
    ColorRect veil;
    ShaderMaterial veilMat;
    float dim, dimTo, flashPower, chargeTimer;
    Vector3 throat, cameraAt;
    const float Hush = 0.42f;

    void MakeAtomic()
    {
        foreach (var c in clouds) AddChild(c);
        var layer = new CanvasLayer { Layer = 0 };
        AddChild(layer);
        veilMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/veil.gdshader") };
        veil = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Material = veilMat };
        layer.AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    static Vector3 Mouth(Monster m) => KaijuView.BreathOrigin(m, new Vector3(
        m.X + MathF.Sin(m.Yaw) * 0.95f * m.R, m.Y + 1.75f * m.R, m.Z + MathF.Cos(m.Yaw) * 0.95f * m.R));

    void GlowAt(Vector3 p, Monster m, float size, float heat)
    {
        // Abyssal and Deepmaw share the cyan row of the fire palette.
        int row = m.Species == Species.Abyssal ? 0 : (int)m.Species;
        Puffs.Add(new Puff
        {
            X = p.X, Y = p.Y, Z = p.Z, Life = 0.10f, S0 = size, S1 = 1.12f * size,
            Turn = U() * Num.Tau, Heat = heat * Calm, Own = row + 1.97f, Pic = Pic.Glow,
            FadeOut = 0.35f, Soft = 1.5f * m.R, R = 1, G = 1, B = 1
        });
    }

    void AtomicRays(World w, Brawl fights, float dt)
    {
        if (stroke.Left > 0 && stroke.Id >= 0 && stroke.Id < w.Monsters.Count)
        {
            var m = w.Monsters[stroke.Id];
            var mouth = Mouth(m);
            var d = stroke.To - mouth;
            float k = Num.Clamp01(stroke.Left / 0.35f);
            if (d.LengthSquared() > 1)
            {
                rays[^1].Set(mouth, d.Normalized(), d.Length(), (0.35f + 0.65f * k) * m.R, 3, Hue(m.Species), m.Species);
                if (stroke.Left > Tuning.AtomicStroke - 0.12f) GlowAt(mouth + d.Normalized() * 0.4f * m.R, m, 1.1f * m.R, 2.5f);
                Light(mouth, 12 * m.R, Hue(m.Species), 6 * k, 0.12f);
                if (m.IsPlayer && !Ui.UiSettings.LessMotion) Shake?.Invoke(mouth, 0.25f * k);
            }
            stroke.Left -= dt;
        }

        bool emit = (chargeTimer -= dt) <= 0;
        if (emit) chargeTimer = 0.03f;
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || fights[m.Id] is not { Charge: >= 0 } fighter) continue;
            float all = Tuning.AtomicCharge(m.R), k = Num.Clamp01(fighter.Charge / all);
            float quiet = 1 - Num.Smooth(Hush - 0.12f, Hush, all - fighter.Charge);
            var o = Mouth(m);
            if (m.IsPlayer) { dimTo = 0.10f + 0.34f * k * k + 0.16f * quiet; throat = o; }
            if (!emit) continue;
            if (quiet > 0.5f)
            {
                // Hold the last bright point still just before release.
                Sparks.Add(o, Vector3.Up * 0.01f, 0.05f, 0.11f * m.R, Colors.White, 14, 0, 0, -1e30f, 0);
                Light(o, 5 * m.R, Colors.White, 5, 0.06f);
                continue;
            }
            if (m.Species == Species.Abyssal) continue; // Its plates already carry the charge up the spine.
            var hue = Hue(m.Species);
            var pale = k > 0.8f ? Colors.White : hue;
            Light(o, (4 + 10 * k) * m.R, hue, 1 + 7 * k * k, 0.12f);
            GlowAt(o, m, (0.4f + 0.8f * k * k) * m.R, 0.12f + 0.55f * k);
            if (m.IsPlayer && !Ui.UiSettings.LessMotion) Shake?.Invoke(o, 0.04f + 0.13f * k);
            for (int i = Many(2 + 6 * k); i > 0; i--)
            {
                var d = new Vector3(N(), N(), N()).Normalized();
                float far = (1.3f + 1.6f * U()) * m.R, fast = 0.30f - 0.08f * k;
                Sparks.Add(o + d * far, -d * far / fast, 0.95f * fast, (0.006f + 0.01f * k) * m.R, pale, 7 + 9 * k, 0, 0, -1e30f, 0.06f);
            }
            Sparks.Add(o, Vector3.Up * 0.01f, 0.09f, (0.10f + 0.22f * k * k) * m.R, pale, 3 + 9 * k, 0, 0, -1e30f, 0);
        }
    }

    // The simulation aims across a flat map. Bring an otherwise hidden ground impact just inside
    // the mouth's horizon and preserve its apparent size. Direct hits keep their actual targets.
    static Vector3 VisibleGround(Vector3 from, Vector3 foot, World world, ref float radius)
    {
        if (Ball.K <= 0) return foot;
        var delta = new Vector2(foot.X - from.X, foot.Z - from.Z);
        float distance = delta.Length(), h = MathF.Max(1, from.Y);
        float horizon = (float)(0.80 * Math.Acos(1 / (1 + (double)h * Ball.K)) / Ball.K);
        if (distance <= horizon || distance < 1) return foot;
        radius *= 0.85f * MathF.Max(0.6f, (horizon + 5 * h) / (distance + 5 * h));
        delta *= horizon / distance;
        float x = from.X + delta.X, z = from.Z + delta.Y;
        return new Vector3(x, MathF.Max(0, world.Island.HeightAt(x, z)), z);
    }

    public void Atomic(Vector3 at, float r, int actor, World w, int struck = -1)
    {
        bool space = Ball.Top != null;
        var who = actor >= 0 && actor < w.Monsters.Count ? w.Monsters[actor] : null;
        float g = space ? 0 : w.Island.HeightAt(at.X, at.Z);
        var foot = space ? at : new Vector3(at.X, MathF.Max(0, g), at.Z);
        if (!space && struck < 0 && who != null)
        {
            bool wall = Ball.K <= 0 && at.Y > foot.Y + 0.15f * who.R &&
                at.DistanceTo(new Vector3(who.X, who.Y, who.Z)) < 0.98f * 1.6f * Tuning.RayLength(who.R, 3);
            foot = VisibleGround(Mouth(who), foot, w, ref r);
            g = w.Island.HeightAt(foot.X, foot.Z);
            if (!wall) at = foot;
        }
        bool sea = !space && g < -0.1f;
        var cloud = clouds[0];
        foreach (var c in clouds)
        {
            if (!c.Alive) { cloud = c; break; }
            if (c.Age > cloud.Age) cloud = c;
        }
        cloud.Start(foot, r, sea, space, U(), Calm);
        glareT = 0;
        glareSlow = cloud.Slow;
        glarePower = 14 * Calm;
        glare.Position = space ? foot : Ball.Of(foot + Vector3.Up * 0.35f * r);
        glare.OmniRange = 5.5f * r;
        stroke = (actor, at, Tuning.AtomicStroke);
        if (!Ui.UiSettings.LessMotion)
            Shake?.Invoke(who is { IsPlayer: true } ? new Vector3(who.X, who.Y, who.Z) : at, 1);
        float distance = cameraAt.DistanceTo(space ? at : Ball.Of(at));
        flashPower = distance > 30 * r ? 0 : Math.Clamp(1.35f - distance / (9 * r), 0.35f, 1);
        if (space) return;

        Eject(foot, r, cloud.Slow, sea);
        if (sea) { Water?.Invoke(foot.X, foot.Z, 0.3f * r, 1.6f); return; }
        if (r > 2500) return;
        Scorch(foot + Vector3.Up, Vector3.Up, 0.55f * r, 90, 9);
        for (int i = 0; i < 9; i++)
        {
            float angle = i * Num.Tau / 9 + N() * 0.3f, d = r * R(0.3f, 0.75f);
            var p = foot + new Vector3(MathF.Cos(angle) * d, 0, MathF.Sin(angle) * d);
            p.Y = Ground(p.X, p.Z);
            if (p.Y > 0.3f) Fire(p, Math.Clamp(R(0.018f, 0.03f) * r, 1.2f, 6), R(25, 45));
        }
    }

    void Eject(Vector3 foot, float r, float slow, bool sea)
    {
        var center = Ball.Of(foot);
        float gravity = r / (slow * slow);
        for (int i = Many(150); i > 0; i--)
        {
            var d = new Vector3(N(), 0.25f + U(), N()).Normalized();
            Sparks.Add(center + d * 0.1f * r, d * R(0.25f, 0.95f) * r / slow, R(1.2f, 3.4f) * slow,
                R(0.0012f, 0.0034f) * r, Ember, 12, 0.30f * gravity, 0.5f, r > 2500 ? -1e30f : foot.Y + 0.1f, 0.05f);
        }
        // Arcs of spray or earth trail the shock front. Their fall time scales with the cloud.
        for (int i = Many(15); i > 0; i--)
        {
            float a = U() * Num.Tau, up = R(0.45f, 0.95f), speed = R(0.30f, 0.62f) * r / slow, thick = R(0.012f, 0.028f) * r;
            var d = new Vector3(MathF.Cos(a), up, MathF.Sin(a));
            var p = center + d * 0.05f * r;
            for (int k = 0; k < 4; k++)
            {
                float v = speed * (1 - 0.17f * k);
                Puffs.Add(new Puff
                {
                    X = p.X, Y = p.Y, Z = p.Z, Vx = d.X * v, Vy = d.Y * v * 1.15f, Vz = d.Z * v,
                    Lift = -0.42f * gravity, Life = (1.5f + up) * slow * R(0.85f, 1.1f),
                    S0 = thick * (0.5f + 0.2f * k), S1 = thick * (1.2f + 0.5f * k), Turn = U() * Num.Tau, Spin = N(),
                    R = sea ? 0.8f : 0.24f, G = sea ? 0.84f : 0.20f, B = sea ? 0.88f : 0.165f,
                    A = 0.62f - 0.10f * k, FadeIn = 0.06f, FadeOut = 0.4f, Pic = k == 0 ? Pic.Rough : Pic.Wisp,
                    Stretch = 0.30f * slow, Soft = thick, Start = 32 * U(), Rate = 5, Heat = sea ? 0 : 0.7f * (1 - 0.25f * k)
                });
            }
        }
        if (sea || r > 2500) return;
        for (int i = Many(60); i > 0; i--)
        {
            var d = new Vector3(N(), 0.3f + U(), N()).Normalized();
            Chunks.Add(foot + d * 0.06f * r, d * R(0.22f, 0.5f) * r, R(0.004f, 0.014f) * r,
                Grey * R(0.6f, 1.6f), R(8, 15), foot.Y, U() < 0.6f ? 1.4f : 0);
        }
    }

    float Whiteout(float time)
    {
        float q = time / 1.9f;
        if (!Ui.UiSettings.Flashing || q >= 1 || flashPower == 0) return 0;
        float k = q < 0.04f ? Num.Smooth(-0.02f, 0.03f, q)
            : q < 0.13f ? Num.Lerp(1, 0.42f, (q - 0.04f) / 0.09f)
            : q < 0.4f ? Num.Lerp(0.42f, 0.18f, (q - 0.13f) / 0.27f)
            : 0.18f * MathF.Pow((1 - q) / 0.6f, 1.6f);
        if (Ui.UiSettings.LessMotion)
            k = 0.30f * MathF.Min(k, 0.42f) * Num.Smooth(0, 0.35f, time) / 0.42f;
        return flashPower * k;
    }

    void DrawAtomic(Camera3D eye, float dt)
    {
        cameraAt = eye.GlobalPosition;
        dim = Num.Damp(dim, dimTo, dimTo > dim ? 5 : 9, dt);
        dimTo = 0;
        float white = Whiteout(glareT + dt);
        veil.Visible = warm > 0 || dim > 0.004f || white > 0.004f;
        if (veil.Visible)
        {
            var size = eye.GetViewport().GetVisibleRect().Size;
            var at = eye.IsPositionBehind(throat) ? size / 2 : eye.UnprojectPosition(throat);
            veilMat.SetShaderParameter(Names.Of("throat"), at / size);
            veilMat.SetShaderParameter(Names.Of("wide"), size.X / size.Y);
            veilMat.SetShaderParameter(Names.Of("dark"), dim);
            veilMat.SetShaderParameter(Names.Of("white"), white);
        }
        if (warm > 0) return;
        int steps = Amount < 0.7f ? 20 : Amount < 0.95f ? 32 : 44;
        foreach (var c in clouds)
        {
            if (!c.Alive) { c.Visible = false; continue; }
            var to = Sky?.SunDir ?? new Vector3(0.4f, 0.8f, 0.3f).Normalized();
            var sun = Sky == null ? Vector3.One : Sky.Tone.Sun * (0.62f * Sky.Tone.Power * Num.Smooth(-0.01f, 0.05f, to.Y));
            var sky = new Vector3(0.44f, 0.56f, 0.72f) * ((1 - 0.93f * (Sky?.Tone.Night ?? 0)) * Num.Lerp(0.85f, 0.16f, Ball.Space));
            c.Draw(dt, steps, to, sun, sky);
        }
    }
}
