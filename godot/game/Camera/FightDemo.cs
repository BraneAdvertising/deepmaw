using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using Godot;

namespace Deepmaw;

/// <summary>The fight lane's own scene: every blow as a strip of pictures through the player's camera. One run films a whole list, one row each.
/// demo/fight.tscn -- --list=deepmaw:gormaul:1:chomp,skritch:ferrox:2:sweep:v --out=folder/name --n=8 --r=8
/// attacker:victim:size of the victim against the attacker:act (chomp, quick, blow, throw, sweep, dash, stomp, ray, down, seize, guard)[:v = seen by the victim's player][:s = from the side]. See tools/dev/fstrip.sh.</summary>
public partial class FightDemo : Node3D
{
    World w; Brawl b; Monster a, v; KaijuView va, vv; ChaseCamera cam; Camera3D side; Fx fx; string[] list; string act = ""; bool byVictim, fromSide, quarter; int row = -1, taken, wait, n; float dur, start, r; Image strip; readonly List<SimEvent> none = new();
    const int W = 420, H = 270; readonly float longest = Main.ArgF("longest", 6); /* giants fly longer */
    public override void _Ready()
    {
        Core.Body.Mover.FightClips = Main.Arg("clips") != "0"; list = Main.Arg("list", "deepmaw:gormaul:1:chomp").Split(','); n = (int)Main.ArgF("n", 8); r = Main.ArgF("r", 8); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new Vector2I(W, H); float y = new World(5).Island.HeightAt(0, 0);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1, TonemapMode = Godot.Environment.ToneMapper.Aces } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-42, 150, 0), LightEnergy = 1.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 40 * r });
        var img = Image.CreateEmpty(64, 64, true, Image.Format.Rgb8); for (int j = 0; j < 64; j++) for (int i = 0; i < 64; i++) img.SetPixel(i, j, (i < 32) == (j < 32) ? new Color(0.42f, 0.44f, 0.41f) : new Color(0.5f, 0.52f, 0.48f)); img.GenerateMipmaps();
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = Vector2.One * 1600 * r }, Position = new Vector3(0, y, 0), MaterialOverride = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(img), Roughness = 1, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / (2 * r), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic } });
        AddChild(fx = new Fx { Ground = (_, _) => y });
    }
    /// <summary>Two bodies before each other, and a second for the feet to settle.</summary>
    void Stage(string line, uint seed, bool seen)
    {
        var q = line.Split(':'); act = q[3]; byVictim = Array.IndexOf(q, "v", 4) > 0; quarter = Array.IndexOf(q, "q", 4) > 0 /* from three quarters: over the shoulder of who strikes, from the side */; fromSide = quarter || Array.IndexOf(q, "s", 4) > 0; float ratio = float.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture), ra = r, rv = r * ratio;
        w = new World(seed); b = new Brawl(); w.Systems.Add(b); a = w.Add(new Monster(Enum.Parse<Species>(q[0], true), 0, 0, ra) { IsPlayer = !byVictim }); v = w.Add(new Monster(Enum.Parse<Species>(q[1], true), 0, act == "dash" ? 0.97f * Tuning.DashReach(ra, rv) : act == "ray" ? 7 * ra : act is "stomp" ? 2.2f * ra + rv : 0.86f * Tuning.Reach(ra, rv), rv, Array.IndexOf(q, "b", 4) > 0 ? 0.15f /* from behind */ : MathF.PI) { IsPlayer = byVictim });
        b.Enter(a, Skill.Of(Level.Normal), act == "blow"); b.Enter(v, Skill.Of(Level.Normal), false); foreach (var p in new[] { Power.Dash, Power.Stomp, Power.Sweep, Power.Ray }) a.Powers.SetLevel(p, 2);
        if (seen)
        {
            foreach (var o in new Node[] { va, vv, cam, side }) o?.QueueFree(); AddChild(va = new KaijuView(a, w.Island) { Fighter = b[0] }); AddChild(vv = new KaijuView(v, w.Island) { Fighter = b[1] }); var me = byVictim ? v : a; AddChild(cam = new ChaseCamera(me) { Ground = w.Island, Scene = w, Fights = b }); cam.Yaw = byVictim ? MathF.PI : 0;
            AddChild(side = new Camera3D { Fov = 40 }); if (fromSide) side.Current = true; else cam.Current = true;
        }
    }
    void Order()
    {
        if (act == "blow" && list[row].EndsWith(":2") && va?.Mover != null) va.Mover.Strokes = 2;   /* ":2": the blow with both fists */
        var f = b[0]; var g = b[1]; switch (act)
        {
            case "sweep": a.In.Sweep = true; break; case "dash": a.In.Dash = true; break; case "stomp": a.In.Stomp = true; break; case "throw": f.Chomps = Tuning.ThrowEvery - 1; f.String = 2; f.BitAt = w.Time; a.In.Bite = true; break; case "hold": f.String = 5; f.BitAt = w.Time; a.In.Bite = true; break; case "quick": g.NoHold = 1; a.In.Bite = true; break;
            case "down": g.Health = 0.02f; a.In.Bite = true; break; case "seize": b.Seize(0, 1); break; case "finish": g.Down = 4; g.FallTime = 0.5f; b.Seize(0, 1); break; case "ray": break; case "lying": g.Down = 5; g.FallTime = 0.5f; a.In.Bite = true; break; default: a.In.Bite = true; break;
        }
    }
    void Step(bool on) { if (act == "finish" && !on && w.Time > 0.1f) b[1].Down = 4; if (act == "lying" && w.Time > 0.1f) { b[1].Down = 5; b[1].FallTime = 0.5f; } a.In.Breath = on && act == "ray" && w.Time < start + 1.3f; a.In.AimYaw = 0; v.In.Guard = act == "guard"; v.In.AimYaw = MathF.PI; w.Step(); }
    /// <summary>How long it lasts until both stand quiet again, worked out without pictures; and a seed in which the rules choose the wanted blow.</summary>
    (float, uint) Length(string line)
    {
        for (uint seed = 5; seed < 60; seed++)
        {
            Stage(line, seed, false); start = 1; while (w.Time < start) Step(false); Order(); Step(true); var f = b[0]; if (act == "blow" && f.Attack != Core.Combat.Attack.Blow || act == "throw" && f.Attack != Core.Combat.Attack.Throw) continue;
            float end = 0; for (int i = 0; i < 60 * longest + 40; i++) { Step(true); bool busy = f.Busy || f.DashT > 0 || f.RayTime > 0 || a.Air || v.Air || MathF.Abs(v.KnockX) + MathF.Abs(v.KnockZ) > 0.25f * v.R || b[1].Prone > 0 || b[1].Fall > 0; if (busy) end = w.Time; } return (act == "finish" ? Brawl.FinishTime : MathF.Min(end + 0.25f - start, longest), seed);
        }
        return (1.5f, 5);
    }
    void Next()
    {
        if (++row >= list.Length) { GD.Print("DONE"); QuitGuard.Now(GetTree()); SetProcess(false); return; }
        uint seed; (dur, seed) = Length(list[row]); Stage(list[row], seed, true); start = 1; while (w.Time < start - 1e-3f) { Step(false); Show(); } Order(); taken = 0; wait = 3; strip = Image.CreateEmpty(W * n, H, false, Image.Format.Rgb8); told = "";
    }
    string told;
    void Show() { va.Draw(1, World.Dt); vv.Draw(1, World.Dt); fx.Apply(w.Events, w); w.Events.Clear(); cam.Follow(1, World.Dt); fx.Rays(w, b, 1, World.Dt); fx.Draw(fromSide ? side : cam, World.Dt); if (!fromSide) return; float d = 5.5f * MathF.Max(a.R, v.R) + 2 * r; var at = new Vector3((a.X + v.X) / 2, a.Y + 1.2f * r, (a.Z + v.Z) / 2); side.Near = 0.5f; side.Far = 4000; side.LookAtFromPosition(at + (quarter ? new Vector3(0.74f * d, 0.42f * d, -0.66f * d) : new Vector3(d, 0.25f * d, 0)), at); }
    public override void _Process(double delta)
    {
        if (strip == null) { Next(); return; } if (wait-- > 0) return;
        var pic = GetViewport().GetTexture().GetImage(); pic.Convert(Image.Format.Rgb8); strip.BlitRect(pic, new Rect2I(0, 0, W, H), new Vector2I(W * taken++, 0)); var f = b[0]; var g = b[1]; string what = f.SweepT >= 0 ? f.SweepT < f.SweepWind ? "wind" : f.Sweeping ? "TURN" : "end" : f.DashT > 0 ? "DASH" : f.RayTime > 0 ? f.Beam.Lit ? "RAY" : "draw" : f.Stomping ? "leap" : f.Attack == Core.Combat.Attack.None ? "-" : $"{f.Attack} {(f.Phase == Phase.Reach && f.T < f.Wind ? "wind" : f.Phase)}{(f.Missed ? " missed" : "")}";
        told += $"{w.Time - start:F2} {what} | hp {g.Health:F2} gap {MathF.Sqrt((a.X - v.X) * (a.X - v.X) + (a.Z - v.Z) * (a.Z - v.Z)) / a.R:F1}R push {MathF.Sqrt(v.KnockX * v.KnockX + v.KnockZ * v.KnockZ) / v.R:F1}{(g.Fall > 0 ? " falls" : g.Down > 0 ? " down" : g.Prone > 0 ? " prone" : g.Stun > 0 ? " dazed" : g.Holder >= 0 ? " held" : g.Braced ? " guard" : "")};";
        if (taken >= n) { string file = $"{Main.Arg("out", "user://fight")}_{row:D2}.png"; strip.SavePng(file); GD.Print($"STRIP {file} {list[row]} {dur:F2} s;{told}"); strip = null; return; }
        float to = start + dur * taken / (n - 1); while (w.Time < to) { Step(true); Show(); } wait = 2;
    }
}
