using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>Teaches the game while it is played: one short line over the claws, gone when the player has done it, never shown again once learned (web: js/coach.js).</summary>
public partial class Coach : RichLine
{
    /// <summary>What the player has done since the match began; the game adds to it.</summary>
    public sealed class Deeds { public float Walked, Turned; public int Eaten, Bites; }
    public Deeds Did = new(); public string Pointed { get; private set; }
    record Step(string Id, Func<Coach, string> Say, Func<Coach, bool> Done = null, Func<Coach, bool> When = null, float Secs = 9, bool Now = false, bool? Foot = false);   // Foot: true = only as a person, false = only as a monster, null = both
    static readonly Step[] Steps =
    {
        new("seen", c => "*It has seen you.* Get behind a house." + (c.hud.S.Foot is { Flares: > 0 } ? $" {K(UiSettings.Label("atomic"))} throws a flare it runs to." : ""), When: c => c.hud.S.Foot is { Danger: 2 }, Secs: 8, Now: true, Foot: true),
        new("big", _ => "*That one can swallow you.* Get away and grow.", When: c => c.Near(r => r.Ratio <= 1 / HudState.Swallow), Secs: 7, Now: true),
        new("prey", _ => "You are big enough now. *Touch it to swallow it.*", When: c => c.Near(r => r.Ratio >= HudState.Swallow), Secs: 7, Now: true),
        /* the first minute: walk, look, eat, run, bite. Everything after that waits until the thing itself is there */
        new("move", _ => (UiSettings.PadInUse ? K("Left stick") : K(UiSettings.KeyName("forward")) + K(UiSettings.KeyName("left")) + K(UiSettings.KeyName("back")) + K(UiSettings.KeyName("right"))) + " Move", c => c.Did.Walked > 3, Foot: null),
        new("look", _ => K(UiSettings.PadInUse ? "Right stick" : "Mouse") + " Look around", c => c.Did.Turned > 1.2f, Foot: null),
        new("eat", c => $"Touch *{c.hud.S.Prey}* and whatever is smaller to eat it. *You grow.*", c => c.Did.Eaten >= 5, c => c.FoodNear),
        new("run", c => K(UiSettings.Label("run")) + (c.hud.S.Powers[1].Level > 0 ? " Hold to run. Tap it to dash." : " Hold to run. Tap it to dash, once that is unlocked."), c => c.Ran > 0.6f, c => c.known.Contains("eat")),
        new("bite", _ => K(UiSettings.Label("bite")) + " Bite what is too big to swallow", c => c.Did.Bites > 1, c => c.BigNear),
        new("guard", _ => K(UiSettings.Label("guard")) + " Hold to guard: *step back or aside without turning your back.*", c => Input.IsActionPressed("guard"), c => c.Near(_ => true) && c.known.Contains("bite")),
        new("counter", _ => $"*It missed.* {K(UiSettings.Label("bite"))} now: a blow into an opening hits harder.", When: c => c.Open, Secs: 5, Now: true),
        new("prize", c => "A glowing core has landed: follow the *gold sign* and eat it" + (c.hud.S.Rivals.Exists(static r => !r.Dead) ? " before your rivals do." : ". You grow faster for a while."), When: c => c.Marked(HudState.MarkKind.Prize), Secs: 8),
        new("bounty", _ => "The *star* marks a tired rival. Knock it down for a reward.", When: c => c.Marked(HudState.MarkKind.Bounty), Secs: 8),
        new("chased", _ => "They chase you while they *see* you. Hide behind buildings or dive until they lose you.", When: c => c.Chased, Secs: 9, Now: true),
        new("islands", c => $"*{c.Land} are food now.* Follow the *white sign* out to sea and swim into one.", When: c => c.Islands && c.hud.S.HeightM < 700 /* news for who has just outgrown the town, not for who comes by a jump */ && c.Marked(HudState.MarkKind.Food), Secs: 9, Now: true),
        new("food", c => c.Town && !c.Islands ? c.FoodNear ? "Not much left here. The *white sign* points to more food for your size." : "Nothing to eat here. The *white sign* points to food." : "The *white sign* points to your next meal.", When: c => c.Marked(HudState.MarkKind.Food), Secs: 8, Now: true),
        new("frenzy", _ => "Eat fast to keep the *frenzy* going. It multiplies your score.", When: c => c.known.Contains("eat") && c.hud.S.Mult >= 2 && !c.hud.Calm.First /* not shown yet */, Secs: 6),
        new("end", _ => "Outgrow the city, the sea, the Earth. *Eat it all.*", When: c => c.known.Contains("bite") && c.hud.S.Mode == "Free Play" && c.Town, Secs: 7),
        new("goal", _ => "The *gold sign* points to your next goal.", When: c => c.Marked(HudState.MarkKind.Goal), Secs: 7),
        new("dive", _ => K(UiSettings.Label("dive")) + " Hold to dive. *Under water nobody on land sees you.*", c => c.Under, c => !c.Space && (c.known.Contains("eat") && c.swum > 2 || c.Chased && c.swum > 0)),
        new("leap", _ => "Hold " + K(UiSettings.Label("jump")) + " under water: you shoot up and *leap out of the sea.*", c => c.Leapt, c => !c.Space && (c.Under || c.known.Contains("dive") && c.Swimming)),
        new("use_power", c => $"Your power is ready: {K(UiSettings.Label(c.Ready()?.Id ?? "dash"))} *{c.Ready()?.Name}*", c => c.Used, c => c.Ready() != null),
        new("ray", _ => "The ray gets hot: *let it cool* before its bar is empty.", When: c => c.hud.S.Powers[4].Level > 0 && c.hud.S.Powers[4].Heat < 0.6f, Secs: 7),
        new("hide", _ => "They only chase what they *see*. Keep houses between you and them.", When: c => c.Did.Walked > 3, Secs: 8, Foot: true),
        new("use", c => "Cars and manholes help: *a car alarm draws them away, a manhole gets you away.*", When: c => c.hud.S.Foot is { Use.Length: > 0 }, Secs: 9, Foot: true),
        new("low", _ => K(UiSettings.Label("dive")) + " Crouch: they notice you later", c => c.hud.S.Foot is { Crouch: true }, When: c => c.hud.S.Foot is { Danger: 1 }, Foot: true),
        new("power", c => $"{Food(c.Power())} unlock *{c.Power()?.Name}*", When: c => c.known.Contains("eat") && c.Town && c.Power() != null),
    };
    static string K(string k) => "{" + k + "}";
    static string Food(HudState.Power p) => p?.Id switch { "dash" => "Cars", "stomp" => "Buildings", "sweep" => "Soldiers and tanks", "ray" => "Streetlights and power poles", _ => "People and animals" };

    readonly HashSet<string> known = new(); readonly HashSet<string> late = new(); Step cur; double t, gap = 0.6; HudState.Power fed; Hud hud;
    /// <summary>Told by the game: the monster swims; a power has been used.</summary>
    public bool Space /* beyond the Earth: no sea there */, Swimming, Used, Under, Leapt, Chased, Grips /* two monsters are at grips: no lessons now, only warnings */, FoodNear, BigNear, /* a rival has struck past the player or into the guard */ Open, Islands /* the sign points at one */; /* what it is called at this size */ public string Land = "Small islands"; bool Town => hud.S.HeightM < 280; /* the first island still counts */ public float Ran; float swum, calm, gone; int at; /* 0 low, 1 on foot, 2 high */ void Named() => hud.Calm.Named = cur?.Id switch { "run" => "dash", "use_power" => Ready()?.Id ?? "", "ray" => "ray", _ => "" }; bool Marked(HudState.MarkKind k) { foreach (var m in hud.S.Marks) if (m.Kind == k) return true; return false; } HudState.Power Ready() { foreach (var p in hud.S.Powers) if (p.Ready) return p; return null; }
    /// <summary>The line on the screen is known now and does not come back.</summary>
    public void Skip() { if (cur == null) return; Learn(cur.Id); Close(1.2); }
    public override void _UnhandledInput(InputEvent e) { if (cur != null && !Busy && IsVisibleInTree() && e.IsActionPressed("skip")) { Skip(); GetViewport().SetInputAsHandled(); } }
    public bool Busy;   // a scene is running: be quiet
    bool Near(Func<HudState.Rival, bool> f) { foreach (var r in hud.S.Rivals) if (r.Near && !r.Dead && !r.Truce && f(r)) return true; return false; }
    HudState.Power Power() { if (fed != null) return fed; foreach (var p in hud.S.Powers) if (p.Level == 0 && p.Have >= 1) return fed = p; return null; }

    public override void _Ready()
    {
        hud = GetParent<Hud>(); AnchorLeft = AnchorRight = 0.5f; AnchorTop = AnchorBottom = 1; OffsetTop = OffsetBottom = -142; Modulate = new Color(1, 1, 1, 0);
        foreach (var s in ((string)Load().GetValue("coach", "known", "")).Split(',')) if (s.Length > 0) known.Add(s);
    }
    static ConfigFile Load() { var c = new ConfigFile(); c.Load("user://coach.cfg"); return c; }
    void Learn(string id) { if (!known.Add(id)) return; var c = Load(); c.SetValue("coach", "known", string.Join(',', known)); c.Save("user://coach.cfg"); }
    public void Forget() { known.Clear(); Restart(); var c = Load(); c.SetValue("coach", "known", ""); c.Save("user://coach.cfg"); }
    public void Restart() { Did = new(); late.Clear(); fed = null; Used = Leapt = Chased = FoodNear = BigNear = Islands = false; Ran = swum = calm = 0; Grips = false; Close(0.6); }
    public string Now => cur?.Id ?? "";
    void Close(double wait) { cur = null; gap = wait; Pointed = null; }

    public override void _Process(double dt) => Tick(dt);
    public void Tick(double dt)
    {
        if (hud.S.Held || hud.S.Shove || hud.S.Below.Told) Modulate = new Color(1, 1, 1, 0); /* at once: nothing shines through what the hands have to do now */ else { /* one sentence at a time: while the big words stand the line waits */ bool hush = (!hud.Calm.All || hud.S.Foot != null) && hud.S.Notice.Length > 0; Modulate = new Color(1, 1, 1, Mathf.MoveToward(Modulate.A, cur != null && !hush ? 1 : 0, (float)dt * (hush ? 8 : 4))); if (hush) { Named(); return; } } if (known.Count >= Steps.Length && cur == null) return; if (Busy || !UiSettings.Hints) { if (cur != null) Close(1); return; }
        swum = Swimming ? swum + (float)dt : 0; if (Input.IsActionPressed("run") && Input.GetVector("left", "right", "forward", "back").Length() > 0.3f) Ran += (float)dt;
        calm = Grips || hud.S.Held || hud.S.Shove || hud.S.Below.On > 0 || hud.S.Below.Told /* no lessons while something comes for it */ ? 3 : calm - (float)dt; if (calm > 0 && cur is { Now: false }) Close(0.6);
        bool foot = hud.S.Foot != null; int place = foot ? 1 : hud.Calm.All ? 0 : 2; if (place != at) { at = place; AnchorTop = AnchorBottom = place > 0 ? 0 : 1; OffsetTop = OffsetBottom = place switch { 0 => -142, 1 => 290, _ => 142 }; } /* where the big words stand, over the hero, never on him */ Named();   /* on foot the person and what it can use stand where the line is otherwise */ foreach (var s in Steps) if ((s.Foot ?? foot) == foot && s != cur && s.Done != null && !known.Contains(s.Id) && s.Done(this)) Learn(s.Id);
        if (cur != null) { t += dt; if (cur.Now && cur.Done == null && t > 1.5 && !cur.When(this)) { Close(0.6); return; } /* a warning whose reason is gone is wrong */ bool ok = cur.Done != null ? cur.Done(this) : t >= cur.Secs; if (ok && t > 0.7) { Learn(cur.Id); Close(0.6); return; } gone = cur.Done != null && cur.When != null && !cur.When(this) ? gone + (float)dt : 0; if (gone > 1.2f) { gone = 0; Close(1); return; } /* the place for it is behind us, "leap out of the sea" on a meadow: it comes back when there is reason again */ if (t > 12) { Learn(cur.Id); Close(3); return; } /* read long enough: it does not come back, in no chapter */ }
        else if ((gap -= dt) > 0) return;
        Step next = null; foreach (var s in Steps) if ((s.Foot ?? foot) == foot && !known.Contains(s.Id) && !late.Contains(s.Id) && (cur == null || s == cur || s.Now) && (calm <= 0 || s.Now) && (s == cur || s.When == null || s.When(this))) { next = s; break; }
        if (next == null) return; if (next != cur) { cur = next; t = 0; } var say = next.Say(this) + "   " + K(UiSettings.Label("skip")) + " skip"; if (at == 2) { var (mid, room) = hud.Free(); Set(say, Block.Px(18), Mathf.Min(room, 760) - 36); float high1 = OffsetBottom - OffsetTop, half = (OffsetRight - OffsetLeft) / 2; OffsetTop = 142; OffsetBottom = 142 + high1; OffsetLeft = mid - half; OffsetRight = mid + half; } else Set(say, Block.Px(18), foot ? 900 : Mathf.Clamp(hud.Size.X - 2 * 235, 380, 900)); /* beside the map, never over it */ Pointed = next.Id == "power" ? fed?.Id : null;
    }
}
