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
        new("prey", c => $"You are bigger than {c.Prey()} now. *Touch it to swallow it.*", When: c => c.Near(r => r.Ratio >= HudState.Swallow), Secs: 7, Now: true),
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
        new("cover", _ => "*The light on the ground:* what stands there hides you while you crouch.", When: c => c.hud.S.Foot is { Hides: true, Crouch: true }, Secs: 7, Now: true, Foot: true),
        new("low", _ => K(UiSettings.Label("dive")) + " Crouch: they notice you later", c => c.hud.S.Foot is { Crouch: true }, When: c => c.hud.S.Foot is { Danger: 1 }, Foot: true),
        new("power", c => $"Eat {Food(c.Power()).ToLower()} to unlock *{c.Power()?.Name}*", When: c => c.known.Contains("eat") && c.Town && c.Power() != null),
    };
    /// <summary>Longest time a line stands, and how long one that was not followed stays away.</summary>
    public const double Most = 6, Later = 60; public bool Shown => cur != null && stands && Modulate.A > 0.05f;
    /// <summary>The line stands where neither the hero nor a foe nor a panel is: broad, in two rows or narrow, as near as can be to the middle under the clock. It stays where it is while that place is free; when somebody walks into it, it goes at once and stands up again elsewhere. No place: no line.</summary>
    void Lay(string say, float dt)
    {
        hud.Bodies.Look(hud); int px = Block.Px(18); if (hud.Size.X < 400 || hud.Size.Y < 300) { Set(say, px, 380); stands = true; hid = 0; return; } /* no window yet */ if (stands && Said == say && hud.Clear(place, 5)) { hid = 0; return; }
        bool was = stands; stands = false; Rect2? best = null; float score = 1e9f, wide = 0; var like = new Vector2(hud.Size.X / 2, 165); foreach (var (max, less) in new[] { (Mathf.Min(hud.Size.X - 60, 760), 0f), (430, 60), (270, 130) }) { Set(say, px, max - 36); if (hud.Room4(new Vector2(OffsetRight - OffsetLeft, OffsetBottom - OffsetTop), like, was ? 26 : 16, out float far) is { } r && far + less < score) { score = far + less; best = r; wide = max - 36; } }
        if (best is { } to) { Set(say, px, wide); place = to; stands = true; hid = 0; Modulate = new Color(1, 1, 1, 0); Position = to.Position; Size = to.Size; } else { Modulate = new Color(1, 1, 1, 0); t = Math.Max(0, t - dt); /* not to be read now: that does not count */ if ((hid += dt) > 3) { hid = 0; Close(4); } }
    }
    static string K(string k) => "{" + k + "}";
    static string Food(HudState.Power p) => p?.Id switch { "dash" => "Cars", "stomp" => "Buildings", "sweep" => "Soldiers and tanks", "ray" => "Streetlights and power poles", _ => "People and animals" };

    readonly HashSet<string> known = new(); Step cur; double t, gap = 0.6; HudState.Power fed; Hud hud;
    /// <summary>Told by the game: the monster swims; a power has been used.</summary>
    public bool Space /* beyond the Earth: no sea there */, Swimming, Used, Under, Leapt, Chased, Grips /* two monsters are at grips: no lessons now, only warnings */, FoodNear, BigNear, /* a rival has struck past the player or into the guard */ Open, Islands /* the sign points at one */; /* what it is called at this size */ public string Land = "Small islands"; bool Town => hud.S.HeightM < 280; /* the first island still counts */ public float Ran; float swum, calm, gone; double clock, hid; Rect2 place; bool stands; readonly Dictionary<string, double> again = new(); readonly HashSet<string> twice = new(); /* a line that was not followed: from then on it may come once more */ void Named() => hud.Calm.Named = cur?.Id switch { "run" => "dash", "use_power" => Ready()?.Id ?? "", "ray" => "ray", _ => "" }; bool Marked(HudState.MarkKind k) { foreach (var m in hud.S.Marks) if (m.Kind == k) return true; return false; } HudState.Power Ready() { foreach (var p in hud.S.Powers) if (p.Ready) return p; return null; }
    /// <summary>The line on the screen is known now and does not come back.</summary>
    public void Skip() { if (cur == null) return; Learn(cur.Id); Close(1.2); }
    public override void _UnhandledInput(InputEvent e) { if (cur != null && !Busy && IsVisibleInTree() && e.IsActionPressed("skip")) { Skip(); GetViewport().SetInputAsHandled(); } }
    public bool Busy;   // a scene is running: be quiet
    bool Near(Func<HudState.Rival, bool> f) { foreach (var r in hud.S.Rivals) if (r.Near && !r.Dead && !r.Truce && f(r)) return true; return false; }
    string Prey() { foreach (var r in hud.S.Rivals) if (r.Near && !r.Dead && !r.Truce && r.Ratio >= HudState.Swallow) return r.Name; return "it"; }
    HudState.Power Power() { if (fed != null) return fed; foreach (var p in hud.S.Powers) if (p.Level == 0 && p.Have >= 1) return fed = p; return null; }

    public override void _Ready()
    {
        hud = GetParent<Hud>(); AnchorLeft = AnchorRight = AnchorTop = AnchorBottom = 0; Modulate = new Color(1, 1, 1, 0);
        foreach (var s in ((string)Load().GetValue("coach", "known", "")).Split(',')) if (s.Length > 0) known.Add(s);
    }
    static ConfigFile Load() { var c = new ConfigFile(); c.Load("user://coach.cfg"); return c; }
    void Learn(string id) { if (!known.Add(id)) return; var c = Load(); c.SetValue("coach", "known", string.Join(',', known)); c.Save("user://coach.cfg"); }
    public void Forget() { known.Clear(); Restart(); var c = Load(); c.SetValue("coach", "known", ""); c.Save("user://coach.cfg"); }
    public void Restart() { cur = null; Did = new(); again.Clear(); twice.Clear(); stands = false; fed = null; Used = Leapt = Chased = FoodNear = BigNear = Islands = false; Ran = swum = calm = 0; Grips = false; Close(0.6); }
    public string Now => cur?.Id ?? "";
    /// <summary>For tests: why nothing stands there.</summary>
    public string Why => $"gap {gap:F1} calm {calm:F1} t {t:F1} hid {hid:F1} stands {stands} size {Size} of {hud.Size} spots {hud.Bodies.Spots.Count}";
    void Close(double wait) { if (cur != null && t > 0.2 && !known.Contains(cur.Id)) { /* seen for a moment only: soon again; long enough to be read: once more, later; the second time was the last */ if (t < 1.5) again[cur.Id] = clock + 8; else if (!twice.Add(cur.Id)) Learn(cur.Id); else again[cur.Id] = clock + Later; } cur = null; stands = false; gap = wait; Pointed = null; }

    public override void _Process(double dt) => Tick(dt);
    public void Tick(double dt)
    {
        if (hud.S.Held || hud.S.Shove || hud.S.Below.Told) Modulate = new Color(1, 1, 1, 0); /* at once: nothing shines through what the hands have to do now */ else { /* one sentence at a time: while the big words stand the line waits */ bool hush = hud.S.Notice.Length > 0; Modulate = new Color(1, 1, 1, Mathf.MoveToward(Modulate.A, cur != null && stands && !hush ? 1 : 0, (float)dt * (hush ? 8 : 4))); if (hush) { Named(); return; } } if (known.Count >= Steps.Length && cur == null) return; if (Busy || !UiSettings.Hints) { if (cur != null) Close(1); return; }
        swum = Swimming ? swum + (float)dt : 0; if (Input.IsActionPressed("run") && Input.GetVector("left", "right", "forward", "back").Length() > 0.3f) Ran += (float)dt;
        calm = Grips || hud.S.Held || hud.S.Shove || hud.S.Below.On > 0 || hud.S.Below.Told /* no lessons while something comes for it */ ? 3 : calm - (float)dt; if (calm > 0 && cur is { Now: false }) Close(0.6);
        bool foot = hud.S.Foot != null; clock += dt; Named();   /* on foot the person and what it can use stand where the line is otherwise */ foreach (var s in Steps) if ((s.Foot ?? foot) == foot && s != cur && s.Done != null && !known.Contains(s.Id) && s.Done(this)) Learn(s.Id);
        if (cur != null) { t += dt; if (cur.Now && cur.Done == null && t > 1.5 && !cur.When(this)) { Close(0.6); return; } /* a warning whose reason is gone is wrong */ bool ok = cur.Done != null && cur.Done(this); if (ok && t > 0.2) { Learn(cur.Id); Close(2); return; } /* done: it goes at once */ gone = cur.Done != null && cur.When != null && !cur.When(this) ? gone + (float)dt : 0; if (gone > 1.2f) { gone = 0; Close(1); return; } /* the place for it is behind us, "leap out of the sea" on a meadow: it comes back when there is reason again */ if (t > Math.Min(Most, cur.Secs)) { if (cur.Done == null) Learn(cur.Id); Close(3); return; } /* six seconds are enough to read it; not followed, it comes back once, a good while later */ }
        else if ((gap -= dt) > 0) return;
        bool waits = cur == null && (hud.Speaking || hud.S.Notice.Length > 0); /* one lesson at a time: somebody speaks, or there is news. A warning does not wait */ Step next = null; foreach (var s in Steps) if ((s.Foot ?? foot) == foot && !known.Contains(s.Id) && !(again.TryGetValue(s.Id, out double from) && clock < from && s != cur) && (cur == null || s == cur || s.Now) && (calm <= 0 && !waits || s.Now) && (s == cur || s.When == null || s.When(this))) { next = s; break; }
        if (next == null) return; if (next != cur) { if (cur != null) Close(0); cur = next; t = 0; } var say = next.Say(this) + "   " + K(UiSettings.Label("skip")) + " skip"; Lay(say, (float)dt); Pointed = next.Id == "power" ? fed?.Id : null;
    }
}
