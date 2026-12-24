using System;
using Deepmaw.Core;
using Deepmaw.Core.Story;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>Chapters 4 to 6: the hospital with its alarm and its ambulances, the cordon round the town, the base with its fence, its horn and hangar 9. Read from the rules, like all the rest.</summary>
public partial class SoundView
{
    /// <summary>Set by the scene of the story.</summary>
    public Hospital Ward; public Garrison Camp;
    float wardAt = -99, campAt = -99, volley, shotAt; /* volley: shots of the last second; thirty rifles are not thirty times one, single cracks stand for them all */ bool[] fenceWas, blockWas, workWas; float doorsWas;
    /// <summary>An alarm rings for a while and then only now and again: it is to frighten, not to be endured for ten minutes.</summary>
    static bool Rings(float age, float first, float every, float again) => age >= 0 && (age < first || (age - first) % every > every - again);
    /// <summary>Shots, tasers and walls of the story: once for every step, the rules forget them at the next.</summary>
    public void Shots()
    {
        if (hit == null) return; if (Police != null) foreach (var b in Police.Bangs) Play(pistol, new Vector3(b.X, b.Y, b.Z), 1);
        if (Ward != null)
        {
            foreach (var z in Ward.Zaps) Play(taser, new Vector3(z.X, z.Y, z.Z), 1);
            foreach (var q in Ward.Fell) { var (x, z) = Ward.Of(0.5f * (q.Ax + q.Bx), 0.5f * (q.Az + q.Bz)); var at = new Vector3(x, Ward.Lot.Y + 2, z); if (q.Lintel) { Play(debris, at, 2, 0.6f); continue; } Play(plaster, at, 3, 1); Play(glass, at, 2, 0.7f); Play(thud, at, 3, 0.8f); }
        }
        if (Camp == null) return; foreach (var b in Camp.Bangs) { volley += 1; if (now > shotAt && Play(rifle, new Vector3(b.X, b.Y, b.Z), volley > 6 ? 0.7f : 1)) shotAt = now + (0.05f + 0.035f * MathF.Min(9, volley)) * (0.5f + GD.Randf()); }
    }
    /// <summary>dB that bring each chapter to about -20.5 LUFS, all but the voices: measured over 150 s played by the test player (tools/port/sound/loud.sh). A giant's chapter was 8 LU louder than that of the hatchling.</summary>
    public static float TrimOf(string chapter) => chapter switch { "spawn" => 4.2f, "beach" => 4.8f, "wanted" => 1.6f, "mercy" => 1.2f, "fort" => -2.7f, "deep" => 2.6f, "titans" => -3.1f, "isles" => -2.6f, "solar" or "horizon" => 1.4f, "world" => -1.2f, _ => 0 };
    /// <summary>How hot the hunt of the story is, for the music.</summary>
    float Hunted()
    {
        float d = Camp is { Alert: > 0.4f } c ? MathF.Min(1, 0.2f + 0.12f * c.Alert + (c.Eyes ? 0.2f : 0)) : 0; if (Ward is { Alert: true } w) { int near = 0; foreach (var n in w.People) if (!n.Gone && n.Mind == Mind.Engage) near++; d = MathF.Max(d, MathF.Min(0.6f, 0.2f + 0.12f * near)); } if (Abyss is { } a) d = MathF.Max(d, a.Mood switch { Hunting.Chase => 0.95f, Hunting.Search => a.Distance < 6 * a.Proto.R ? 0.5f : 0.25f, _ => 0 }); if (Reactor is { Dead: false, Rise: > 0 }) d = 1; return d;
    }
    void Tale(float dt)
    {
        volley *= MathF.Exp(-dt);
        if (Ward is { } h)
        {
            for (int i = 0; i < h.Fleet.Length; i++) { var a = h.Fleet[i]; if (a.State != Trip.Off && a.Lights && a.Speed > 1) Siren(200 + i, new Vector3(a.X, MathF.Max(0, world.Island.HeightAt(a.X, a.Z)) + 1.8f, a.Z), true); }
            var mid = new Vector3(h.Lot.X, h.Lot.Y + 5, h.Lot.Z); if (h.Alert && wardAt < 0) wardAt = now; if (h.Alert && Rings(now - wardAt, 15, 38, 6)) Hold("codeblack", 0, -28, mid, 2.2f, 1, "Town", 8);
            if (h.Broken < 5) { var q = Hospital.Rooms[2]; var (x, z) = h.Of(0.5f * (q.X0 + q.X1), 0.5f * (q.Z0 + q.Z1)); var at = new Vector3(x, h.Lot.Y + 2, z); if (HeardAt(at, 1, 2).Gain > 0.05f) Hold("ward", 0, h.Alert ? -40 : -36, at, 1, 1, "Near", 2); }
        }
        if (Camp is Cordon ring)
        {
            var B = ring.Blocks; bool first = blockWas == null || blockWas.Length != B.Count; if (first) blockWas = new bool[B.Count]; for (int i = 0; i < B.Count; i++) if (B[i].Broken != blockWas[i]) { blockWas[i] = B[i].Broken; if (!first && B[i].Broken) { var at = new Vector3(B[i].X, B[i].Y + 1, B[i].Z); Play(fence, at, 3); Play(crash, at, 3, 0.8f); } }
            if (ring.Nearest(ear.X, ear.Z, true) is { } b) { var at = new Vector3(b.X, b.Y + 1, b.Z); if (HeardAt(at, 1.2f, 1).Gain > 0.06f) Hold("engine", 300, -33, at, 1.2f, 0.72f, "Near", 1); }   // the jeeps stand there with their motors running
        }
        if (Camp is Fort f)
        {
            if (f.Alert >= 1.5f && campAt < 0) campAt = now; else if (f.Alert < 0.3f) campAt = -99; if (campAt > 0 && !f.Chase && Rings(now - campAt, 12, 42, 5)) Hold("klaxon", 0, -27, new Vector3(f.Bx, world.Island.HeightAt(f.Bx, f.Bz) + 12, f.Bz), 4.5f, 1, "Town", 6);
            bool first = fenceWas == null; fenceWas ??= new bool[f.FenceDown.Length]; for (int i = 0; i < fenceWas.Length; i++) if (f.FenceDown[i] >= 0 && !fenceWas[i]) { fenceWas[i] = true; if (first) continue; var (x, z, _) = f.Fence[i]; Play(fence, new Vector3(x, world.Island.HeightAt(x, z) + 1.5f, z), 2); }
            workWas ??= new bool[f.Works_.Count]; for (int i = 0; i < workWas.Length; i++) if (f.Works_[i] is { Down: true } s && !workWas[i]) { workWas[i] = true; if (first) continue; var at = new Vector3(s.X, s.Y + 0.4f * s.High, s.Z); if (s.Kind is Works.Radar or Works.Tower or Works.Watch) { Play(steel, at, 6); Play(groan, at, 5, 0.8f); } else if (s.Kind == Works.Fuel) Play(explode, at, 7); else Collapse(at, 60, true); }
            if (f.Doors > 0 && doorsWas == 0) Play(readied, new Vector3(f.Nine.X, f.Nine.Y + 6, f.Nine.Z), 12); if (f.Doors > doorsWas && f.Doors < 1) Hold("doors", 0, -20, new Vector3(f.Nine.X, f.Nine.Y + 6, f.Nine.Z), 2.2f, 0.85f, "Near", 12); if (f.Doors >= 1 && doorsWas is > 0 and < 1) Play(thud, new Vector3(f.Nine.X, f.Nine.Y + 6, f.Nine.Z), 20); doorsWas = f.Doors;
        }
    }
}
