using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw.Ui;

/// <summary>
/// What a rival is about to do, on its own body, where the eye rests, and not only as a word in the corner. Three signs that differ in shape as well as in colour:
/// a blow comes: a ring closes on it and meets the inner one in the moment it strikes; a closed inner ring means a guard holds it, one broken in four means it goes through a guard, only a step helps.
/// it announces something big: an arc that fills. It stands open: four wedges point at it.
/// A leap, a ray and a sweep each have one big answer (Openings.cs, Beats): while that key is ready its picture stands in the middle of the ring: sweep against a leap, dash against a ray, ray against a sweep.
/// The word under it is only there the first times. Lines alone, no shader.
/// </summary>
public partial class FightSign : Control
{
    enum Sign { None, Blow, Through, Warns, Open, Leap, Breath, Swing } enum Key { None, Sweep, Dash, Ray }
    static readonly Color Red = new(1, 0.32f, 0.2f), Amber = new(1, 0.72f, 0.2f), White = new(1, 1, 1), Dark = new(0, 0, 0, 0.55f);
    static readonly int[] told = new int[8]; const int Lessons = 6;
    Sign sign, was; Key key; float u, on, size = 60, pulse, high = 720; Vector2 at; string word = "";

    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); Visible = false; }

    /// <summary>Once a picture. rules: the fight as this computer knows it, a guest's as well; hush: a scene runs, or somebody holds the player.</summary>
    public void Show(Brawl rules, World w, Monster me, Camera3D cam, bool hush, float dt)
    {
        var now = Sign.None; Monster who = null; float near = 1e9f; if (rules != null && !hush && UiSettings.Hints && me.Alive) foreach (var m in w.Monsters)
        {
            if (m == me || !m.Alive || rules[m.Id] is not { Down: <= 0 } f) continue; float dx = m.X - me.X, dz = m.Z - me.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > 4 * (m.R + me.R)) continue;
            bool blow = f.Attack is not (Attack.None or Attack.Seize) && f.Phase == Phase.Reach && f.Victim == me.Id, tail = f.SweepT >= 0 && f.SweepT < f.SweepWind && d < 1.15f * Brawl.SweepReach(m, me); var s = blow ? f.Attack == Attack.Throw || f.Fierce || m.R >= Tuning.WardBig * me.R ? Sign.Through : Sign.Blow : tail ? Sign.Swing : f.DashT > 0 && f.Foe == me.Id ? Sign.Leap : f.Warns > 0 && f.Able && (f.Foe == me.Id || f.Foe < 0) ? f.Coming switch { Coming.Leap => Sign.Leap, Coming.Ray => Sign.Breath, _ => Sign.Warns } : f.Bare > 0 ? Sign.Open : Sign.None;
            if (s == Sign.None) continue; if (s == Sign.Open) d += 1000 * m.R; /* a danger comes first */ if (d >= near) continue; near = d; now = s; who = m; u = Mathf.Clamp(blow ? f.T / MathF.Max(1e-3f, f.Contact) : tail ? f.SweepT / MathF.Max(1e-3f, f.SweepWind) : f.DashT > 0 ? 1 : f.Warns, 0, 1);
        }
        if (who != null) { var mid = new Vector3(who.X, who.Y + 1.15f * who.R, who.Z); if (cam.IsPositionBehind(mid)) now = Sign.None; else 
            {
                /* the camera counts in points of the window, the HUD in its own, which are larger or smaller (size of the words, 4K) */
                var own = GetGlobalTransformWithCanvas().AffineInverse(); var room = own.BasisXform(GetViewportRect().Size); high = room.Y; Vector2 a = own * cam.UnprojectPosition(mid), b = own * cam.UnprojectPosition(mid + 0.8f * who.R * cam.GlobalBasis.X), o = own * Vector2.Zero;
                size = Mathf.Clamp(a.DistanceTo(b), 0.055f * high, 0.13f * high); at = a.Clamp(o + new Vector2(0.1f * room.X, 0.2f * high), o + new Vector2(0.9f * room.X, 0.66f * high)); if (at.Y > o.Y + 0.52f * high) at.X = MathF.Min(at.X, o.X + 0.72f * room.X); /* not under the map */
            } }
        if (now != Sign.None && rules[me.Id] is { } my) key = now switch { Sign.Leap when rules.CanSweep(my) || my.SweepT >= 0 => Key.Sweep, Sign.Breath when rules.CanDash(my) => Key.Dash, Sign.Swing when rules.CanFire(my) || my.RayTime > 0 => Key.Ray, _ => Key.None };
        if (now != Sign.None && now != was) { word = told[(int)now]++ < Lessons ? now switch { Sign.Blow => "Guard or step back", Sign.Through => "Too strong to guard: step aside", Sign.Warns => "Watch out", Sign.Leap => key == Key.Sweep ? "It will leap: sweep" : "It will leap: step aside", Sign.Breath => key == Key.Dash ? "It draws breath: dash into it" : "It draws breath: guard or step aside", Sign.Swing => key == Key.Ray ? "It swings: step back and fire" : "Guard or step back", _ => "Strike now" } : ""; }
        if (who != null && rules[who.Id] is { } hit && hit.HurtBy == me.Id && w.Time - hit.HurtAt < 0.3f && now != Sign.Open) { now = Sign.None; on = 0; } /* the player's own blow lands: nothing stands before the fist */ pulse += dt; if (now != Sign.None) sign = now; was = now; on = Mathf.MoveToward(on, now != Sign.None ? 1 : 0, dt * (now != Sign.None ? 14 : 7)); Visible = on > 0; if (Visible) QueueRedraw();
    }
    void Ring(float r, float from, float to, Color c, float wide) { DrawArc(at, r, from, to, 40, Dark with { A = Dark.A * c.A }, wide + 3, true); DrawArc(at, r, from, to, 40, c, wide, true); }
    /// <summary>The key that beats it, as in the row of powers: two chevrons, a turning arrow, a cone.</summary>
    void Glyph(float r, Color c, float wide)
    {
        void Line(params Vector2[] p) { for (int i = 0; i < p.Length; i++) p[i] = at + r * p[i]; DrawPolyline(p, Dark with { A = Dark.A * c.A }, 1.4f * wide + 3, true); DrawPolyline(p, c, 1.4f * wide, true); }
        switch (key)
        {
            case Key.Dash: Line(new(-0.8f, -0.7f), new(-0.1f, 0), new(-0.8f, 0.7f)); Line(new(0.1f, -0.7f), new(0.8f, 0), new(0.1f, 0.7f)); break;
            case Key.Sweep: Ring(0.8f * r, -0.9f, 3.9f, c, 1.4f * wide); Line(new(0.05f, -0.75f), new(0.55f, -0.65f), new(0.6f, -0.1f)); break;
            case Key.Ray: Line(new(0.8f, -0.75f), new(-0.8f, 0), new(0.8f, 0.75f), new(0.8f, -0.75f)); break;
        }
    }
    public override void _Draw()
    {
        float h = high, wide = MathF.Max(2, 0.0065f * h); Color Of(Color c, float a = 1) => c with { A = a * on };
        switch (sign)
        {
            case Sign.Blow or Sign.Swing: Ring(size, 0, Mathf.Tau, Of(Red), wide); Ring(size * (1 + 1.5f * (1 - u)), 0, Mathf.Tau, Of(White, 0.35f + 0.65f * u), wide); break;
            case Sign.Through: for (int i = 0; i < 4; i++) Ring(size, i * Mathf.Pi / 2 + 0.3f, (i + 1) * Mathf.Pi / 2 - 0.3f, Of(Red), 1.8f * wide); Ring(size * (1 + 1.5f * (1 - u)), 0, Mathf.Tau, Of(White, 0.35f + 0.65f * u), wide); break;
            case Sign.Warns or Sign.Leap or Sign.Breath: Ring(size, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * MathF.Max(0.02f, u), Of(Amber), wide); break;
            case Sign.Open: float beat = UiSettings.Flashing ? 0.12f * MathF.Sin(9 * pulse) : 0; for (int i = 0; i < 4; i++) { var o = Vector2.FromAngle(Mathf.Pi / 4 + i * Mathf.Pi / 2); var s = o.Orthogonal(); var p = at + o * size * (0.95f + beat); DrawColoredPolygon(new[] { p, p + size * (0.42f * o + 0.24f * s), p + size * (0.42f * o - 0.24f * s) }, Of(Amber)); } break;
        }
        if (sign is Sign.Leap or Sign.Breath or Sign.Swing) Glyph(0.42f * size, Of(White), wide);
        if (word.Length == 0) return; var font = GetThemeDefaultFont(); int px = (int)(0.034f * h); var w = font.GetStringSize(word, HorizontalAlignment.Left, -1, px).X; var q = at + new Vector2(-0.5f * w, size * 1.15f + px + 6); DrawStringOutline(font, q, word, HorizontalAlignment.Left, -1, px, 6, Of(new Color(0, 0, 0), 0.8f)); DrawString(font, q, word, HorizontalAlignment.Left, -1, px, Of(White));
    }
}
