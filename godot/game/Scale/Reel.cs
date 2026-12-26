using System; using System.Collections.Generic; using System.Globalization;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>Films moves as the player sees them, in the running game: -- --reel=file.png --acts=walk,run,turn,jump,eat --who=gormaul --r=3 --at=4,40 [--yaw=3.14 --n=8 --sea=x,z --len=seconds filmed --up=metres above the ground, for a roof]. Act crowd (with --mode=free --r=300): three rivals of its size all round, everybody fights; it prints how much of the hero is hidden and how much of the picture a rival fills. Act rise: it grows to --to times its size, and the largest step of the eye from picture to picture is printed, in sizes of the hero. A row of the picture for each act.
/// Only the pictures of the film are drawn; between them the rules, the bodies and the camera go on in steps of a fifteenth of a second.</summary>
public sealed class Reel
{
    static readonly int W = (int)Main.ArgF("wide", 480), H = W * 9 / 16; readonly string file; readonly string[] acts; readonly int n; readonly Main main; readonly Vector2 at, sea; readonly float yaw; readonly List<Image> pictures = new(); int act, taken; float t; bool started; public const float Dt = 1 / 15f;
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Vector2 Place(string s, Vector2 other) { if (s == null) return other; var p = s.Split(','); return new(F(p[0]), F(p[1])); }
    public Reel(Main m, string f)
    {
        main = m; file = f; acts = Main.Arg("acts", "walk,run,turn").Split(','); n = (int)Main.ArgF("n", 8); at = Place(Main.Arg("at"), new(4, 40)); var w = m.World.Island; yaw = Main.ArgF("yaw", MathF.PI); float th = Main.ArgF("place", MathF.PI / 2), r = m.Player.R, d = w.CoastAt(th) + 60 + 9 * r; sea = Place(Main.Arg("sea"), new(MathF.Cos(th) * d, MathF.Sin(th) * d));
    }
    /// <summary>How long an act is filmed, and how long it has gone on before.</summary>
    (float lead, float len) Times(string a) { float k = MathF.Sqrt(MathF.Max(1.4f, main.Player.R) / 1.4f); return a switch { "walk" => (2, 1.1f * main.Player.StrideLength / MathF.Max(0.1f, 0.6f * main.Player.Speed)), "run" => (2, 0.8f * main.Player.StrideLength / main.Player.Speed), "jump" => (1, 1.2f * MathF.Pow(k, 0.7f)), "eat" => (0.5f, 2.2f * MathF.Pow(k, 0.4f)), "emerge" => (2.2f * k, 2.6f * k), "dive" => (1.5f, 2.6f * k), "lens" or "between" => (0.07f, 1.6f), "enter" => (0.02f, 6.6f), "won" or "lost" or "time" => (1.5f, 5.6f), "crowd" => (0.6f, 14), "sunk" => (0.6f, 9), "rise" => (0.6f, 10), "idle" => (5.8f, 5 * MathF.Sqrt(k)), "floating" => (2.5f, 4 * MathF.Sqrt(k)), "swim" or "boost" => (2, 2.4f * MathF.Sqrt(k)), _ => (1.2f, 1.8f * MathF.Pow(k, 0.5f)) }; }
    public bool Wet(string a) => a is "sunk" or "swim" or "boost" or "floating" or "dive" or "emerge" or "swimturn";
    /// <summary>The keys of an act at a moment (t from the first picture on).</summary>
    public void Keys(ref Command k)
    {
        string a = acts[Math.Min(act, acts.Length - 1)]; float go = Wet(a) ? yaw + MathF.PI : yaw, on = 1; k = new Command();
        switch (a)
        {
            case "run": k.Run = true; break; case "boost": k.Run = t > 0; break; case "floating": on = t < -1 ? 1 : 0; break; case "turn" or "swimturn": go += MathF.Max(0, t) * 1.3f; break; case "about": if (t > 0) go += MathF.PI; break; case "stop": on = t < 0 ? 1 : 0; break; case "start": on = t < 0 ? 0 : 1; break;
            case "rise": on = 0.7f; break; case "crowd": go += 0.5f * t + 0.8f * MathF.Sin(t); on = t % 5 < 3.4f ? 0.7f : 0; k.Bite = t % 1.7f < 0.2f; k.Sweep = t % 6 > 5.8f; break; case "jump": k.Jump = t is > 0 and < 0.3f; break; case "eat": on = -1; break; case "roar" or "idle" or "stand" or "enter" or "won" or "lost" or "time" or "lens" or "between" or "sunk": on = 0; break; case "grow": if (t > 0 && main.Player.PeakR < 6.2f) { main.Player.R = main.Player.PeakR = 6.3f; main.Player.Mass = Growth.MassOf(6.3f); main.Player.Form = 2; } on = 0; break; case "bite": k.Bite = t is > 0 and < 0.2f; on = 0; break; case "sweep": k.Sweep = t is > 0 and < 0.2f; on = 0; break;
            case "ray": k.Breath = t > 0; k.AimYaw = yaw; on = 0; break; case "guard": k.Guard = t > 0; on = 0; break; case "stomp": k.Stomp = t is > 0 and < 0.2f; on = 0; break; case "dash": k.Dash = t is > 0 and < 0.2f; break; case "dive": k.Down = t > 0; break; case "emerge": k.Down = t < -0.15f; k.Jump = t >= -0.15f; on = 0.6f; break;
        }
        if (a == "sunk" && main.World.Monsters.Count > 1 && main.World.Monsters[1] is { Alive: true } beaten && beaten.R < main.Player.R) { var p = main.Player; float dx = beaten.X - p.X, dz = beaten.Z - p.Z; go = MathF.Atan2(dx, dz); on = dx * dx + dz * dz > 3 * p.R * p.R ? 0.5f : 0; k.Bite = t > 0 && t % 1.2f < 0.2f; }   // the hero has beaten it: he goes there and takes it
        if (t > Main.ArgF("halt", 1e9f)) on = 0; /* it stops and watches */ if (on < 0) main.HuntOnce(ref k); else { k.MoveX = MathF.Sin(go) * on; k.MoveZ = MathF.Cos(go) * on; if (a == "walk") { k.MoveX *= 0.6f; k.MoveZ *= 0.6f; } }
    }
    /// <summary>One call a frame of the engine: goes on to the next picture. play: one fifteenth of a second of the game.</summary>
    public void Step(Action<float> play)
    {
        if (act >= acts.Length) return; string a = acts[act]; var (lead, len) = Times(a); len = Main.ArgF("len", len);
        if (!started)
        {
            if (Main.Arg("late") != null) { float l = Main.ArgF("late", 0); main.Ahead(() => main.World.Time >= l); } /* --late: seconds of the match that pass first, for snow that lies */ started = true; t = -lead; var p = main.Player; bool there = a is "enter" or "won" or "lost" or "time" or "crowd" or "rise"; /* where the match has put it */ float to = there ? p.Yaw : Wet(a) ? yaw + MathF.PI : yaw; var o = there ? new Vector2(p.X, p.Z) : Wet(a) ? sea : at; float r = main.Start; p.R = p.PrevR = r; p.Mass = Growth.MassOf(r); p.X = p.PrevX = o.X; p.Z = p.PrevZ = o.Y; p.Y = p.PrevY = Wet(a) ? -1.25f * r : main.World.Island.HeightAt(o.X, o.Y) + Main.ArgF("up", 0); p.Vx = p.Vz = p.Vy = 0; p.Sunk = 0; p.Air = false; p.Yaw = p.PrevYaw = to; main.Eye.Yaw = p.Yaw + Main.ArgF("side", 0); main.Eye.Pitch = Main.ArgF("pitch", 0.22f); if (a == "roar") main.Body.Mover?.Roar(1.4f); if (a == "enter") main.Enter(); if (a == "sweep") p.Powers.SetLevel(Power.Sweep, 2); /* the hero of a film has learnt nothing yet */ over = false; if (a == "crowd") Crowd(); if (a == "sunk") Sunk();
        }
        if (Main.Arg("hud") == null) foreach (var c in main.GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) ((CanvasLayer)c).Visible = false; float next = len * taken / n; do { play(Dt); t += Dt; Post(); if (a == "crowd") See(); if (a == "sunk" && main.World.Match is { Ending: not Core.Modes.Ending.None }) main.Closing(Dt); if (a == "rise") Rise(len); if (a is "won" or "lost" or "time") End(a); if (a is "lens" or "between" && main.World.Monsters.Count > 1) { var o = main.World.Monsters[1]; var p = main.Player; float b = a == "lens" ? 4.2f : 2.6f; o.R = o.PrevR = p.R * Main.ArgF("victim", 1); o.X = o.PrevX = p.X - MathF.Sin(yaw + 0.25f) * b * p.R; o.Z = o.PrevZ = p.Z - MathF.Cos(yaw + 0.25f) * b * p.R; o.Y = o.PrevY = main.World.Island.HeightAt(o.X, o.Z); o.In = default; o.Yaw = o.PrevYaw = yaw; } } while (t < next); shoot = true;
    }
    /// <summary>The end of a duel in deep water (--mode=duel --foe=gormaul --rival=1.35, or 0.7 for the hero as the eater): the smaller one is knocked down beside the other.</summary>
    void Sunk()
    {
        var p = main.Player; var o = main.World.Monsters[1]; if (main.World.Match is not { } M || M.Brawl is not Core.Combat.Brawl b) return; M.Setup.Truce = 0; float a = p.Yaw + 0.5f, big = MathF.Max(o.R, p.R); o.X = o.PrevX = p.X + MathF.Sin(a) * 2.4f * big; o.Z = o.PrevZ = p.Z + MathF.Cos(a) * 2.4f * big; o.Y = o.PrevY = -1.25f * o.R; o.Yaw = o.PrevYaw = a + MathF.PI; o.Vx = o.Vz = 0; var beaten = o.R > p.R ? p : o; b.Topple(beaten.Id, 9, 0.2f, 0); b[beaten.Id].Health = 0.02f;
    }
    void Crowd()
    {
        var p = main.Player; if (main.World.Match is { } M) M.Setup.Truce = 0; int k = 0; foreach (var o in main.World.Monsters) if (o != p) { float a = p.Yaw + (k == 0 ? 0.4f : k == 1 ? 2.75f : -1.9f), d = (k == 1 ? 3.6f : 2.6f) * p.R; o.R = o.PrevR = o.PeakR = p.R * (k == 0 ? 1.15f : k == 1 ? 1 : 0.8f); o.Mass = Growth.MassOf(o.R); o.Form = Growth.Form(o.R); o.X = o.PrevX = p.X + MathF.Sin(a) * d; o.Z = o.PrevZ = p.Z + MathF.Cos(a) * d; o.Y = o.PrevY = p.Y; o.Yaw = o.PrevYaw = a + MathF.PI; k++; }
    }
    Vector3 was; float wasR, jump, jumpAt;
    void Rise(float len)
    {
        var p = main.Player; var e = (main.Eye.GlobalPosition - new Vector3(p.X, p.Y, p.Z)) / p.R; if (wasR > 0 && t > 0.3f) { float d = (e - was).Length(); if (d > jump) { jump = d; jumpAt = p.R; } } was = e; wasR = p.R; if (Main.Arg("say") != null) GD.Print($"RISE {t:F2} R {p.R:G5} eye {e} stage {Ladder.StageOf(p.R)}");
        if (t > 0) { p.R = main.Start * MathF.Pow(Main.ArgF("to", 4), MathF.Min(1, t / len)); p.PeakR = MathF.Max(p.PeakR, p.R); p.Mass = Growth.MassOf(p.R); p.Form = Growth.Form(p.PeakR); } if (t > len * (n - 1) / n - Dt) { GD.Print($"SHOT rising to R {p.R:G5}: largest step of the eye {jump:F2} R at R {jumpAt:G5}"); jump = 0; }
    }
    Camera3D post;
    /// <summary>--post=x,y,z,tox,toy,toz: a camera that stands there and looks at that place, for what falls while the hero goes on.</summary>
    void Post()
    {
        if (Main.Arg("post") is not { } s) return; if (post == null) { var q = s.Split(','); main.AddChild(post = new Camera3D { Fov = Main.ArgF("fov", 45), Near = 0.5f, Far = 20000 }); post.LookAtFromPosition(new Vector3(F(q[0]), F(q[1]), F(q[2])), new Vector3(F(q[3]), F(q[4]), F(q[5]))); }
        post.MakeCurrent(); RenderingServer.GlobalShaderParameterSet("kaiju_arm", 0f);
    }
    int seen, bad, full; float hiddenAll, fills;
    /// <summary>In numbers what a film shows: which of nine points of the hero lie behind a rival or off the picture, and the share of the picture the largest rival takes.</summary>
    void See()
    {
        var cam = main.Eye; var p = main.Player; var e = cam.GlobalPosition; var inv = cam.GlobalTransform.AffineInverse(); float tan = MathF.Tan(Mathf.DegToRad(cam.Fov) / 2), wide = 16 / 9f, most = 0; int hid = 0; var right = inv.Basis.Inverse().X;
        for (int j = 0; j < 9; j++)
        {
            var q = new Vector3(p.X, p.Y + (0.5f + 0.8f * (j / 3)) * p.R, p.Z) + right * (j % 3 - 1) * 0.6f * p.R; var v = inv * q; bool gone = v.Z > 0 || MathF.Abs(v.Y) > -v.Z * tan || MathF.Abs(v.X) > -v.Z * tan * wide;
            foreach (var o in main.World.Monsters) if (o != p && o.Alive && !gone) for (int s = 1; s < 24 && !gone; s++) { var w = e.Lerp(q, s / 24f); float dx = w.X - o.X, dz = w.Z - o.Z; gone = w.Y < o.Y + 2.3f * o.R && w.Y > o.Y && dx * dx + dz * dz < 0.55f * o.R * o.R && s / 24f > 0; }
            if (gone) hid++;
        }
        foreach (var o in main.World.Monsters) if (o != p && o.Alive) { var v = inv * new Vector3(o.X, o.Y + 1.15f * o.R, o.Z); float d = MathF.Max(-v.Z, 0.3f * o.R); if (v.Z > 0.5f * o.R) continue; float Span(float at, float half, float edge) => MathF.Max(0, MathF.Min(edge, at + half) - MathF.Max(-edge, at - half)) / (2 * edge); most = MathF.Max(most, Span(v.X / d, 0.8f * o.R / d, tan * wide) * Span(v.Y / d, 1.15f * o.R / d, tan)); }
        seen++; hiddenAll += hid / 9f; fills += most; if (hid >= 5) bad++; if (most > 0.4f) full++; if (Main.Arg("say") != null) GD.Print($"SEE {t:F2} hidden {hid}/9 rival {most:F2} arm {cam.Arm / p.R:F1} swing {Num.AngDiff(cam.Yaw, MathF.Atan2(p.X - e.X, p.Z - e.Z)):F2}"); 
        if (t > Main.ArgF("len", 14) * (n - 1) / n - Dt && seen > 20) { GD.Print($"SHOT seeing R {p.R:F0}: {seen} pictures, hero hidden {100 * hiddenAll / seen:F0} % on average, more than half of him in {100f * bad / seen:F0} %; largest rival takes {100 * fills / seen:F0} % of the picture, over 40 % in {100f * full / seen:F0} %"); seen = 0; bad = full = 0; hiddenAll = fills = 0; }
    }
    bool shoot, over;
    /// <summary>The end of a match, made to happen: won: the hero swallows its rival; lost: the other way round; time: the clock runs out and the rival is larger. One of them for each run.</summary>
    void End(string a)
    {
        var M = main.World.Match; if (M == null) return; if (M.Ending != Core.Modes.Ending.None) { main.Closing(Dt); return; } var p = main.Player; var o = main.World.Monsters[1]; if (t < 0 || over) return; over = true; M.Setup.Truce = 0;
        if (a == "time") { o.R = 1.6f * p.R; o.Mass = Growth.MassOf(o.R); M.Setup.Length = M.Elapsed; return; }
        var (big, prey) = a == "won" ? (p, o) : (o, p); big.R = 1.5f * prey.R; big.Mass = Growth.MassOf(big.R); o.X = o.PrevX = p.X + MathF.Sin(p.Yaw) * 1.4f * big.R; o.Z = o.PrevZ = p.Z + MathF.Cos(p.Yaw) * 1.4f * big.R; o.Yaw = o.PrevYaw = p.Yaw + MathF.PI; o.Y = o.PrevY = main.World.Island.HeightAt(o.X, o.Z);
        if (M.Brawl is Core.Combat.Brawl b) { b[prey.Id].Down = 9; b.Seize(big.Id, prey.Id); }
    }
    /// <summary>After the engine has drawn: takes the picture.</summary>
    public void Take()
    {
        if (!shoot) return; shoot = false; var i = main.GetViewport().GetTexture().GetImage(); { float c = Main.ArgF("crop", 0.62f); int w = (int)(i.GetWidth() * c), h = (int)(i.GetHeight() * c); i = i.GetRegion(new Rect2I((i.GetWidth() - w) / 2, (int)((i.GetHeight() - h) * 0.55f), w, h)); } i.Resize(W, H, Image.Interpolation.Lanczos); i.Convert(Image.Format.Rgb8); if (Main.Arg("each") != null) { i.SaveJpg($"{file[..^4]}_{taken:D3}.jpg", 0.92f); i.Resize(16, 9); } /* a long film: every picture a file of its own */ pictures.Add(i); if (++taken < n) return; GD.Print($"REEL {acts[act]} R {main.Player.R:F2} at {main.Player.X:F0},{main.Player.Y:F1},{main.Player.Z:F0} eaten {main.Player.Eaten}"); taken = 0; started = false;
        if (++act < acts.Length) return; var s = Image.CreateEmpty(Math.Min(16384, W * n), H * acts.Length, false, Image.Format.Rgb8); for (int k = 0; k < pictures.Count; k++) s.BlitRect(pictures[k], new Rect2I(0, 0, W, H), new Vector2I(W * (k % n), H * (k / n))); s.SavePng(file); GD.Print($"SHOT {file}"); QuitGuard.Now(main.GetTree());
    }
}
