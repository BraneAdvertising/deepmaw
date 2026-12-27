using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>
/// What of the HUD is shown now. A beginner's first minute: himself, the map and one line of help. After it the rest comes in piece by piece.
/// A power has no place on the screen before it is unlocked; then it comes in, with a word under it that goes once it has been used. Signs stand over rivals only while they matter.
/// "Show everything" (UiSettings.ShowAll) keeps the whole picture from the first moment. On foot and in a room with friends nothing is held back.
/// </summary>
public sealed class Calm
{
    /// <summary>Seconds the beginner's screen stays empty, and between the pieces that come after it.</summary>
    public const float Quiet = 60, Step = 2.5f, Enter = 0.6f, Gone = 5;
    public enum Part { Clock, Rivals, Frenzy, Goals }
    readonly HudState S; public float Age; public bool Fresh; readonly HashSet<string> used = new(); readonly float[] came = new float[5], level = new float[5]; readonly Dictionary<string, float> dead = new(); float want = 0;
    public Calm(HudState s) { S = s; var c = new ConfigFile(); c.Load("user://coach.cfg"); Old = c.HasSectionKey("coach", "powers") ? false : true; foreach (var p in ((string)c.GetValue("coach", "powers", "")).Split(',')) if (p.Length > 0) used.Add(p); }
    readonly bool Old; /* the power the line of help speaks of: it is there with the word */ public string Named = "";
    public bool All => UiSettings.ShowAll || S.Foot != null;
    /// <summary>A match begins. fresh: nobody has finished one on this computer yet.</summary>
    public void Begin(bool fresh) { Fresh = fresh; Age = 0; dead.Clear(); Array.Clear(came); Array.Clear(level); if (!fresh && Old && used.Count == 0) foreach (var p in S.Powers) used.Add(p.Id); /* who played before this was counted knows them all */ }
    public bool First => Fresh && Age < Quiet && !All;
    public bool Shows(Part p) => All || S.Friends && p != Part.Frenzy || !Fresh || Age >= Quiet + Step * (int)p || p == Part.Rivals && Danger();
    bool Danger() { foreach (var r in S.Rivals) if (Matters(r)) return true; return false; }

    /// <summary>Near enough to touch, dangerous and not far, or spoken of just now.</summary>
    public bool Matters(HudState.Rival r) => !r.Dead && (r.Alarm > 0 || r.Near && !r.Truce || !r.Truce && r.Ratio <= 1 / HudState.Swallow && r.Far < 45 || r.Name.Length > 0 && S.Notice.Contains(r.Name, StringComparison.OrdinalIgnoreCase));
    /// <summary>In the list at the top right. In the first minute only who matters; later all that live, and the dead for a moment.</summary>
    public bool Lists(HudState.Rival r) => All || S.Friends || (Fresh && Age < Quiet + Step * (int)Part.Rivals ? Matters(r) : !r.Dead || dead.TryGetValue(r.Name, out float t) && t < Gone);
    /// <summary>Whether a sign stands over it or at the edge for it.</summary>
    public bool Signs(in HudState.Mark m) { if (m.Kind != HudState.MarkKind.Rival || All || S.Friends) return true; foreach (var r in S.Rivals) if (r.Species == m.Species && (m.Text ?? "").StartsWith(r.Name, StringComparison.OrdinalIgnoreCase)) { if (Matters(r)) return true; } else continue; foreach (var r in S.Rivals) if (r.Species == m.Species) return false; return true; }

    public void Tick(float dt)
    {
        Age += dt; foreach (var r in S.Rivals) if (r.Dead) dead[r.Name] = dead.GetValueOrDefault(r.Name) + dt; else dead.Remove(r.Name); bool fight = false; foreach (var r in S.Rivals) fight |= !r.Dead && !r.Truce && r.Near;
        for (int i = 0; i < 5; i++)
        {
            var p = S.Powers[i]; bool now = p.Active || p.Cooldown > 0, risen = level[i] == 0 && p.Level > 0 && Age > 3; if (p.Level == 0) { came[i] = 0; level[i] = 0; continue; } /* what is unlocked is there, and stays */ if (!First && came[i] <= 0) came[i] = 1e-3f;
            /* unlocked in this match, used, known already, of use now, or the quiet minute is over */
            if (came[i] <= 0) { if (risen || now || !First && (!Fresh || Age > Quiet + Step * (4 + i)) || First && (p.Id == Named || (p.Id == "dash" ? S.Chased || fight : p.Id is "sweep" or "ray" && fight))) came[i] = 1e-3f; } else came[i] += dt; level[i] = p.Level;
            if (now && used.Add(p.Id)) Save();
        }
    }
    void Save() { var c = new ConfigFile(); c.Load("user://coach.cfg"); c.SetValue("coach", "powers", string.Join(',', used)); c.Save("user://coach.cfg"); }
    /// <summary>0: it has no place; up to 1: it is there.</summary>
    public float In(int i) => All ? 1 : S.Powers[i].Level == 0 || came[i] <= 0 ? 0 : UiSettings.LessMotion ? 1 : Mathf.Clamp(came[i] / Enter, 0, 1);
    public bool Moving { get { if (All) return false; for (int i = 0; i < 5; i++) if (In(i) is > 0 and < 1) return true; return false; } }
    /// <summary>The word under it, until it has been used once.</summary>
    public string Under(HudState.Power p) => used.Contains(p.Id) ? "" : p.Id switch { "atomic" => "Big blast", "dash" => "Leap ahead", "stomp" => "Shockwave", "sweep" => "Spin and hit", _ => "Hold to fire" };
    /// <summary>For tests: as if nothing had been used yet.</summary>
    public void Forget() => used.Clear();
}
