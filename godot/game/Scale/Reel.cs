using System; using System.Collections.Generic; using System.Globalization;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>Films moves as the player sees them, in the running game: -- --reel=file.png --acts=walk,run,turn,jump,eat --who=gormaul --r=3 --at=4,40 [--yaw=3.14 --n=8 --sea=x,z --len=seconds filmed --up=metres above the ground, for a roof]. A row of the picture for each act.
/// Only the pictures of the film are drawn; between them the rules, the bodies and the camera go on in steps of a fifteenth of a second.</summary>
public sealed class Reel
{
    const int W = 480, H = 270; readonly string file; readonly string[] acts; readonly int n; readonly Main main; readonly Vector2 at, sea; readonly float yaw; readonly List<Image> pictures = new(); int act, taken; float t; bool started; public const float Dt = 1 / 15f;
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture); static Vector2 Place(string s, Vector2 other) { if (s == null) return other; var p = s.Split(','); return new(F(p[0]), F(p[1])); }
    public Reel(Main m, string f)
    {
        main = m; file = f; acts = Main.Arg("acts", "walk,run,turn").Split(','); n = (int)Main.ArgF("n", 8); at = Place(Main.Arg("at"), new(4, 40)); var w = m.World.Island; yaw = Main.ArgF("yaw", MathF.PI); float th = Main.ArgF("place", MathF.PI / 2), r = m.Player.R, d = w.CoastAt(th) + 60 + 9 * r; sea = Place(Main.Arg("sea"), new(MathF.Cos(th) * d, MathF.Sin(th) * d));
    }
    /// <summary>How long an act is filmed, and how long it has gone on before.</summary>
    (float lead, float len) Times(string a) { float k = MathF.Sqrt(MathF.Max(1.4f, main.Player.R) / 1.4f); return a switch { "walk" => (2, 1.1f * main.Player.StrideLength / MathF.Max(0.1f, 0.6f * main.Player.Speed)), "run" => (2, 0.8f * main.Player.StrideLength / main.Player.Speed), "jump" => (1, 1.2f * MathF.Pow(k, 0.7f)), "eat" => (0.5f, 2.2f * MathF.Pow(k, 0.4f)), "emerge" => (2.2f * k, 2.6f * k), "dive" => (1.5f, 2.6f * k), "lens" or "between" => (0.07f, 1.6f), "idle" => (5.8f, 5 * MathF.Sqrt(k)), "floating" => (2.5f, 4 * MathF.Sqrt(k)), "swim" or "boost" => (2, 2.4f * MathF.Sqrt(k)), _ => (1.2f, 1.8f * MathF.Pow(k, 0.5f)) }; }
    public bool Wet(string a) => a is "swim" or "boost" or "floating" or "dive" or "emerge" or "swimturn";
    /// <summary>The keys of an act at a moment (t from the first picture on).</summary>
    public void Keys(ref Command k)
    {
        string a = acts[Math.Min(act, acts.Length - 1)]; float go = Wet(a) ? yaw + MathF.PI : yaw, on = 1; k = new Command();
        switch (a)
        {
            case "run": k.Run = true; break; case "boost": k.Run = t > 0; break; case "floating": on = t < -1 ? 1 : 0; break; case "turn" or "swimturn": go += MathF.Max(0, t) * 1.3f; break; case "about": if (t > 0) go += MathF.PI; break; case "stop": on = t < 0 ? 1 : 0; break; case "start": on = t < 0 ? 0 : 1; break;
            case "jump": k.Jump = t is > 0 and < 0.3f; break; case "eat": on = -1; break; case "roar" or "idle" or "stand" or "lens" or "between": on = 0; break; case "bite": k.Bite = t is > 0 and < 0.2f; on = 0; break; case "sweep": k.Sweep = t is > 0 and < 0.2f; on = 0; break;
            case "ray": k.Breath = t > 0; k.AimYaw = yaw; on = 0; break; case "guard": k.Guard = t > 0; on = 0; break; case "stomp": k.Stomp = t is > 0 and < 0.2f; on = 0; break; case "dash": k.Dash = t is > 0 and < 0.2f; break; case "dive": k.Down = t > 0; break; case "emerge": k.Down = t < -0.15f; k.Jump = t >= -0.15f; on = 0.6f; break;
        }
        if (on < 0) main.HuntOnce(ref k); else { k.MoveX = MathF.Sin(go) * on; k.MoveZ = MathF.Cos(go) * on; if (a == "walk") { k.MoveX *= 0.6f; k.MoveZ *= 0.6f; } }
    }
    /// <summary>One call a frame of the engine: goes on to the next picture. play: one fifteenth of a second of the game.</summary>
    public void Step(Action<float> play)
    {
        if (act >= acts.Length) return; string a = acts[act]; var (lead, len) = Times(a); len = Main.ArgF("len", len);
        if (!started)
        {
            started = true; t = -lead; var p = main.Player; var o = Wet(a) ? sea : at; float r = main.Start; p.R = p.PrevR = r; p.Mass = Growth.MassOf(r); p.X = p.PrevX = o.X; p.Z = p.PrevZ = o.Y; p.Y = p.PrevY = Wet(a) ? -1.25f * r : main.World.Island.HeightAt(o.X, o.Y) + Main.ArgF("up", 0); p.Vx = p.Vz = p.Vy = 0; p.Sunk = 0; p.Air = false; p.Yaw = p.PrevYaw = Wet(a) ? yaw + MathF.PI : yaw; main.Eye.Yaw = p.Yaw; main.Eye.Pitch = Main.ArgF("pitch", 0.22f); if (a == "roar") main.Body.Mover?.Roar(1.4f);
        }
        if (Main.Arg("hud") == null) foreach (var c in main.GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) ((CanvasLayer)c).Visible = false; float next = len * taken / n; do { play(Dt); t += Dt; if (a is "lens" or "between" && main.World.Monsters.Count > 1) { var o = main.World.Monsters[1]; var p = main.Player; float b = a == "lens" ? 4.2f : 2.6f; o.R = o.PrevR = p.R * Main.ArgF("victim", 1); o.X = o.PrevX = p.X - MathF.Sin(yaw + 0.25f) * b * p.R; o.Z = o.PrevZ = p.Z - MathF.Cos(yaw + 0.25f) * b * p.R; o.Y = o.PrevY = main.World.Island.HeightAt(o.X, o.Z); o.In = default; o.Yaw = o.PrevYaw = yaw; } } while (t < next); shoot = true;
    }
    bool shoot;
    /// <summary>After the engine has drawn: takes the picture.</summary>
    public void Take()
    {
        if (!shoot) return; shoot = false; var i = main.GetViewport().GetTexture().GetImage(); { float c = Main.ArgF("crop", 0.62f); int w = (int)(i.GetWidth() * c), h = (int)(i.GetHeight() * c); i = i.GetRegion(new Rect2I((i.GetWidth() - w) / 2, (int)((i.GetHeight() - h) * 0.55f), w, h)); } i.Resize(W, H, Image.Interpolation.Lanczos); i.Convert(Image.Format.Rgb8); pictures.Add(i); if (++taken < n) return; GD.Print($"REEL {acts[act]} R {main.Player.R:F2} at {main.Player.X:F0},{main.Player.Y:F1},{main.Player.Z:F0} eaten {main.Player.Eaten}"); taken = 0; started = false;
        if (++act < acts.Length) return; var s = Image.CreateEmpty(W * n, H * acts.Length, false, Image.Format.Rgb8); for (int k = 0; k < pictures.Count; k++) s.BlitRect(pictures[k], new Rect2I(0, 0, W, H), new Vector2I(W * (k % n), H * (k / n))); s.SavePng(file); GD.Print($"SHOT {file}"); QuitGuard.Now(main.GetTree());
    }
}
