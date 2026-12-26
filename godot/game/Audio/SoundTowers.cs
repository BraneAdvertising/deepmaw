using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Towers that go over, and made things that act on each other (pack acts, tools/port/sound/acts.py).
/// A tower: its frame groans while it leans, panes burst along it, a roar grows with its speed and travels with its upper half, the street is struck first near its foot, then farther and farther out, and for some ten seconds things still give way.</summary>
public partial class SoundView
{
    Cue strain, slam, settle, clank, cageLand, cageRattle, chainTaut, ropeTaut, lineSnap, chuteOpen, balloonPop, quenched, glued, slipped; float straining, /* a tower is on its way down: the general roar of breaking makes room for it, or the blow at the end is lost */ toppling = -9;
    void Acts(SoundBank b)
    {
        strain = b.Cue("tower.strain", pri: 5, carry: 2.4f, gap: 0.5f); slam = b.Cue("tower.slam", pri: 8, carry: 5, gap: 0.1f); settle = b.Cue("tower.settle", pri: 2.5f, carry: 2, gap: 1.5f); slam.Heavy = 0.5f; clank = b.Cue("magnet.clank", pri: 3, carry: 1.6f, gap: 0.05f); cageLand = b.Cue("cage.land", pri: 5, carry: 2, gap: 0.2f); cageRattle = b.Cue("cage.rattle", pri: 3.5f, carry: 1.7f, gap: 0.2f);
        chainTaut = b.Cue("chain.taut", pri: 3, carry: 1.5f, gap: 0.25f); ropeTaut = b.Cue("rope.taut", pri: 2.8f, carry: 1.3f, gap: 0.25f); lineSnap = b.Cue("line.snap", pri: 4, carry: 1.7f, gap: 0.1f); chuteOpen = b.Cue("chute.open", pri: 3, carry: 1.7f, gap: 0.2f); balloonPop = b.Cue("pop", pri: 3, carry: 1.4f, gap: 0.04f); quenched = b.Cue("quench", pri: 3, carry: 1.2f, gap: 0.3f); glued = b.Cue("glue", pri: 2, carry: 1, gap: 0.3f); slipped = b.Cue("slip", pri: 2.5f, carry: 1.1f, gap: 0.3f);
    }

    // ---- a tower goes over ----
    static float Bulk(Fall f) => Math.Clamp(0.3f * f.Tall, 4, 90);
    /// <summary>Every picture while it moves.</summary>
    void Leans(Fall f)
    {
        if (!f.Tower || f.Only) return; float r = Bulk(f), sin = MathF.Sin(f.Angle), high = f.Tall * MathF.Cos(f.Angle); var way = new Vector3(f.DirX, 0, f.DirZ); var foot = new Vector3(f.HingeX, f.HingeY - f.Drop, f.HingeZ); Vector3 On(float u) => foot + way * (u * f.Tall * sin) + Vector3.Up * (u * high);
        if (f.Time < f.Hold || f.Angle < 0.35f) { if (now > straining) { straining = now + 1.7f + 0.6f * GD.Randf(); Play(strain, On(0.3f), r, 0.75f - 0.4f * Num.Clamp01(f.Angle / 0.35f)); } }
        float go = Num.Clamp01(f.Turning * f.Tall / 28); if (go > 0.03f) toppling = now + 0.2f; if (go > 0.03f) Hold("tower.roar", f.Id, -22 + 1.6f * Mathf.LinearToDb(go) /* it swells to the end, and the blow stands over it */, On(0.65f), 4.5f, Mathf.Lerp(1.25f, 0.62f, Hearing.Of(r)), "Near", r);
        if (f.Time > 0.3f * f.Hold && GD.Randf() < (float)Math.Min(0.1, GetProcessDeltaTime()) * (2 + 7 * go)) Play(GD.Randf() < 0.6f ? window : shatter, On(0.2f + 0.8f * GD.Randf()), MathF.Max(2, 0.3f * r), 0.35f + 0.4f * go);
    }
    /// <summary>It lies: struck along its length, from the foot to the tip, then what still gives way.</summary>
    void Lies(Fall f)
    {
        if (!f.Tower || f.Only) return; float r = Bulk(f), reach = MathF.Sin(MathF.Min(f.Angle, 1.5f)) * f.Tall; var way = new Vector3(f.DirX, 0, f.DirZ); var foot = new Vector3(f.HingeX, f.Ground + 1, f.HingeZ);
        After(slam, foot + way * (0.45f * reach), r, 0, 1); After(slam, foot + way * (0.95f * reach), 0.7f * r, 0.16f + 0.0012f * f.Tall, 0.8f); if (OnFoot || r > 12) After(quake, foot + way * (0.6f * reach), r, 0.05f, 0.8f);
        for (int i = 0; i < 3; i++) After(settle, foot + way * (reach * (0.25f + 0.3f * i)), 0.6f * r, 1.6f + 3.1f * i + GD.Randf(), 0.95f - 0.22f * i); After(steel, foot + way * (0.7f * reach), 0.5f * r, 2.4f + 2 * GD.Randf(), 0.5f);
    }

    // ---- made things and each other ----
    int met; readonly List<(Making.Body Body, float Next)> cages = new(); readonly Dictionary<object, bool> tight = new(); readonly Dictionary<int, float> flying = new(); readonly List<object> slack = new(); readonly List<int> down_ = new();
    static Vector3 G(Making.V v) => new(v.X, v.Y, v.Z); static float Long(Making.Body b) => 2 * MathF.Max(b.Half.X, MathF.Max(b.Half.Y, b.Half.Z));
    void Between(float dt)
    {
        if (Maker == null) return; if (Maker.Meetings.Count < met) met = 0;
        for (; met < Maker.Meetings.Count; met++)
        {
            var q = Maker.Meetings[met]; if (Maker.World.Time - q.At > 0.5f) continue; var at = G(q.Where); float a = 0.4f * Long(q.By), b = q.To == null ? a : 0.4f * Long(q.To);
            switch (q.What)
            {
                case Met.Stuck: Play(clank, at, MathF.Min(a, b)); break;
                case Met.Drawn: for (int i = 0; i < 4; i++) After(clank, at + new Vector3(GD.Randf() - 0.5f, 0, GD.Randf() - 0.5f) * 4, 1.8f, 0.25f + 0.45f * i + 0.3f * GD.Randf(), 1 - 0.12f * i); break;   // cars
                case Met.Caged: Play(cageLand, at, MathF.Max(a, 0.2f)); if (Iron(q.By) < 0.12f && Main_(q.By.Thing) is { } s) OfStuff(s, Does.Fall, at, Long(q.By), 1); cages.Add((q.By, now + 0.9f)); break;
                case Met.Tied: Play(Metal(q) ? chainTaut : ropeTaut, at, 0.5f, 0.35f); break; case Met.Snapped: Play(lineSnap, at, 0.8f); break;
                case Met.Popped: Play(balloonPop, at, a); break; case Met.Quenched: Play(quenched, at, a); break; case Met.Melted: Play(quenched, at, a, 0.4f); break; case Met.Glued: Play(glued, at, a); break; case Met.Slipped: Play(slipped, at, a); break; case Met.Shorted: case Met.Jolted: Play(zap, at, MathF.Max(0.4f, a)); break; case Met.Squashed: Play(flesh, at, MathF.Max(0.3f, b), 0.6f); break;
            }
        }
        /* whoever is inside shakes the bars, less as it tires; it ends when the cage lets go */
        for (int i = cages.Count - 1; i >= 0; i--) { var (body, next) = cages[i]; if (body.Gone || !body.Held) { cages.RemoveAt(i); continue; } if (now < next) continue; Play(cageRattle, G(body.Centre), 0.4f * Long(body)); cages[i] = (body, now + 0.7f + 1.1f * GD.Randf()); }
        foreach (var t in Maker.Ties) { float over = (t.To - t.From).Length / MathF.Max(0.1f, t.Long); tight.TryGetValue(t, out bool was); bool is_ = was ? over > 0.93f : over > 1; if (is_ && !was) Play(Main_(t.Line) is { } s && Stuffed.Of(s) == Matter.Metal ? chainTaut : ropeTaut, G((t.From + t.To) * 0.5f), MathF.Max(0.5f, 0.15f * t.Long)); tight[t] = is_; }
        if (tight.Count > 0) { slack.Clear(); foreach (var k in tight.Keys) if (k is not Maker.Tie t || t.Gone || !Maker.Ties.Contains(t)) slack.Add(k); foreach (var k in slack) tight.Remove(k); }
        foreach (var m in Maker.All)
        {
            var b = m.Body; if (b.Gone || b.Piece) continue; if (Maker.Of(b).Pulls > 0) Hold("magnet.hum", b.Id, -41 + MathF.Min(8, 0.6f * Maker.Of(b).Pulls), G(b.Centre), 1, 1.1f - 0.03f * MathF.Min(10, Maker.Of(b).Pulls), "Near", 0.4f * Long(b));
            if (b.Speed.Y < -1.4f && !b.Rests && b.Half.X > 0.8f && (Maker.Doings.Of(b).Nature.Can & Making.Can.Glide) != 0) { var top = G(b.Centre) + Vector3.Up * b.Half.Y; if (!flying.ContainsKey(b.Id)) Play(chuteOpen, top, 0.4f * Long(b)); flying[b.Id] = now; Hold("chute.flutter", b.Id, -33, top, 1.4f, Mathf.Clamp(1.35f - 0.06f * Long(b), 0.7f, 1.3f), "Near", 0.4f * Long(b)); }
        }
        if (flying.Count > 0) { down_.Clear(); foreach (var (k, v) in flying) if (v < now - 1.5f) down_.Add(k); foreach (int k in down_) flying.Remove(k); }
    }
    float Iron(Making.Body b) => Maker.Of(b).Iron; bool Metal(Meeting q) { foreach (var t in Maker.Ties) if (t.A == q.By && t.B == q.To) return Main_(t.Line) is { } s && Stuffed.Of(s) == Matter.Metal; return false; }
}
