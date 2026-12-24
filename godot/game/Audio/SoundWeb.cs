using System;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What the web version's synthesiser sounded and the port had no moment for (js/audio.js, js/feel.js): people who point and stare, tyres, the loudspeaker of the police, things that burn, sparks, joints of the machine, a helicopter that comes by, the counter on the screen. Packs: bake.js cues, web.</summary>
public partial class SoundView
{
    Cue ooh, skid, megaphone, fire, zap, servo, clunk, helipass, pinch, beat, woosh, showdown, feast; readonly Cue[] combo = new Cue[3]; readonly AudioStreamPlayer[] ticks = new AudioStreamPlayer[3];
    void Web(SoundBank b)
    {
        ooh = b.Cue("ooh", Kin.Town, 1.5f, 1.5f, 7); skid = b.Cue("skid", Kin.Town, 1.5f, 1.2f, 1.2f); megaphone = b.Cue("megaphone", Kin.Town, 2, 2.2f, 9); fire = b.Cue("fire", pri: 2, carry: 1.3f, gap: 1.5f); zap = b.Cue("zap", pri: 2.5f, carry: 1.3f, gap: 0.15f); servo = b.Cue("servo", pri: 2, carry: 1.1f, gap: 0.6f); clunk = b.Cue("clunk", pri: 4, carry: 1.3f, gap: 0.15f); helipass = b.Cue("helipass", pri: 3, carry: 2, gap: 14); pinch = b.Cue("pinch", pri: 2, gap: 0.3f);
        beat = b.Cue("feel.beat", Kin.Always, 3, gap: 2.5f, db: -3); woosh = b.Cue("feel.woosh", Kin.Always, 3, gap: 1, db: -3); showdown = b.Cue("feel.showdown", Kin.Always, 5, gap: 9, db: 0); feast = b.Cue("feel.chapter", Kin.Always, 5, gap: 5, db: 1); for (int i = 0; i < 3; i++) combo[i] = b.Cue("feel.combo" + (i + 1), Kin.Always, 3, gap: 0.5f, db: -4);
    }
    readonly float[] fast = new float[64], passing = new float[32], flew = new float[32]; readonly bool[] warned = new bool[64]; Vector3 burning; float burns = -99, limbs, called = 6, bigWas; int chain, mult = 1, notices; float ticked;
    static readonly int[] Five = { 0, 2, 4, 7, 9 };

    void WebMoments(float dt)
    {
        if (now < burns) Play(fire, burning, 3, 0.7f);
        /* a cruiser that stops short, and the loudspeaker of one that stands and sees the monster */
        Vector3 speaker = default; float near = 1e9f; bool loud = false;
        if (Police != null) for (int i = 0; i < Police.Fleet.Length; i++) { var c = Police.Fleet[i]; if (c.State == Core.Story.Drive.Off) { fast[i] = 0; continue; } var at = new Vector3(c.X, MathF.Max(0, world.Island.HeightAt(c.X, c.Z)) + 1.5f, c.Z); Brakes(i, c.Speed, at, dt); if (c.State == Core.Story.Drive.Parked && Police.Eyes) Nearest(at); }
        if ((Army ?? world.Match?.Army) is { } army) for (int i = 0; i < army.Units.Length && i < 32; i++)
            {
                var v = army.Units[i]; if (!v.Live) { flew[i] = 0; fast[32 + i] = 0; continue; } var at = new Vector3(v.X, v.Y + 1.5f, v.Z);
                if (!v.Flies) { if (v.Kind == Core.Combat.Unit.Patrol) { Brakes(32 + i, v.Speed, at, dt); if (v.Target >= 0) Nearest(at); } continue; }
                if (v.Kind == Core.Combat.Unit.Jet) continue; float d = at.DistanceTo(ear); if (flew[i] > 0 && dt > 0) { float comes = (flew[i] - d) / dt; if (passing[i] > 4 && comes < 0 && d < 5 * arm) Play(helipass, at, 5, 0.8f); passing[i] = comes; } flew[i] = d;
            }
        if (loud && now > called && Play(megaphone, speaker, 1)) called = now + 9 + 7 * GD.Randf();
        /* the machine is never quite still */
        if ((limbs -= dt) <= 0) { limbs = 2.5f + 4 * GD.Randf(); foreach (var m in world.Monsters) if (m.Alive && m.Species == Species.Ferrox && !(m.Downed > 0)) Play(servo, V(m), m.R, 0.4f); }
        Counter(dt);
        void Nearest(Vector3 at) { float d = at.DistanceTo(ear); if (d > 6 * arm + 30 || d > near) return; near = d; speaker = at; loud = true; }
    }
    void Brakes(int i, float speed, Vector3 at, float dt) { fast[i] = MathF.Max(speed, fast[i] - 9 * dt); if (fast[i] > 7 && speed < 0.45f * fast[i]) { fast[i] = speed; Play(skid, at, 1); } }
    /// <summary>Something burns there for a while: only the last and nearest is heard.</summary>
    void Burns(Vector3 at) { if (at.DistanceTo(ear) > 6 * arm + 40) return; burning = at; burns = now + 11; }

    /// <summary>js/feel.js: a tick for a bite, higher with the chain; a chord for each new multiplier; a beat for every step in size; the news of a match.</summary>
    void Counter(float dt)
    {
        if (hero is not { Alive: true } h || ending >= 0) return;
        if (h.Frenzy is { } z)
        {
            if (z.Chain > chain && now - ticked > 0.22f && Bank.One("feel.pickup") is { } t && !Silent)
            {
                ticked = now; int n = Math.Min(z.Chain, 9), k = 0; while (k < 2 && ticks[k] is { Playing: true }) k++; var p = ticks[k]; if (p == null) AddChild(p = ticks[k] = new AudioStreamPlayer { Bus = "Air", Stream = t.Stream }); p.PitchScale = MathF.Pow(2, (Five[n % 5] + 12 * (n / 5) - 2 - 8 * Hearing.Of(h.R)) / 12f); p.VolumeDb = -33 - t.M - 0.5f * talk; p.Play(); Heard("feel.pickup", -33); if (Tally != null) { Tally.TryGetValue("feel.pickup", out int c); Tally["feel.pickup"] = c + 1; }
            }
            if (z.Mult > mult && z.Mult is 2 or 4 or 7 && z.Mult != mult) Say(combo[z.Mult == 2 ? 0 : z.Mult == 4 ? 1 : 2]); chain = z.Chain; mult = z.Mult;
        }
        if (bigWas <= 0 || h.R < 0.7f * bigWas) bigWas = h.R; else if (h.R > 1.25f * bigWas) { bigWas = h.R; if (now - grewAt > 1.2f) Say(beat); }
        if (world.Match is { } g) { if (notices > g.Notices.Count) notices = 0; for (; notices < g.Notices.Count; notices++) if (g.Notices[notices].What is Core.Modes.News.DareDone or Core.Modes.News.BountyPaid && (g.Notices[notices].Who < 0 || g.Notices[notices].Who == h.Id)) Say(feast); }
    }
    float grewAt = -9;
}
