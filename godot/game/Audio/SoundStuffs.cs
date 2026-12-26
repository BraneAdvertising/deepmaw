using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Sound;
using Godot;
using Making;

namespace Deepmaw.Sounds;

/// <summary>To listen to and to measure (demo/sound_play.tscn --scene=stuff [--only=wood] [--calls]): every kind of stuff breaks, falls, is struck, puts itself together and rolls, as a cup, a chair and a car, four metres in front of a person; or every animal with a voice calls. Prints when.</summary>
public partial class SoundStuffs : Node3D
{
    SoundView sound; Fx fx; Camera3D eye; readonly List<(string Name, Action Do, float For, Action<float> While)> all = new(); int at = -1; float t, next = 2; static readonly string[] Examples = { "glass", "wood", "steel", "stone", "cloth", "water", "paper", "plastic" }; static readonly float[] Metres = { 0.15f, 0.9f, 5 };
    public override void _Ready()
    {
        AddChild(eye = new Camera3D { Current = true }); AddChild(sound = new SoundView(null, null) { Hears = false, Bare = true, ListenerR = 0.7f, Ear = Vector3.Zero }); sound.Score.Level = -90; sound.Score.LayerDb = -60; var p = new Vector3(0, 0, -4); string only = Main.Arg("only");
        if (Main.Arg("calls") is { } those) { Words.Fill(); foreach (var f in those.Contains(',') ? those.Split(',') : Calls.Families) { string w = f; Making.Thing q = null; string r = f switch { "goose" => "duck", "gull" => "pigeon", "hen" => "chicken", "raven" => "crow", _ => f }; try { q = Recipes.Make(r, 1); } catch (Exception) { } if (q == null) { GD.Print($"NO THING {r}"); continue; } all.Add(($"call.{f}", () => GD.Print($"CALL {w} {q.Size.Length:F2} m {sound.Call(q, r, w, p)}"), 4.5f, null)); } return; }
        if (Main.Arg("deeds") != null)   /* what things were told to do: "a|b" says them, otherwise a dozen */
        {
            Words.Fill(); foreach (var say in Main.Arg("say", "singing cat|singing chair|a glass that plays music|a snoring bear|a ticking clock|a laughing cake|a crying teddy bear|a talking lamp|dancing dog|waltzing chair|breakdancing robot|a horse that gallops|flying eagle|a car that honks").Split('|'))
            {
                var f = Words.Understand(say); Making.Thing q; try { q = f.Make(1); } catch (Exception) { GD.Print($"NO THING {say}"); continue; } if (q.Mood != "sleeping" && (q.Deeds == null || q.Deeds.Count == 0)) { GD.Print($"NO DEED {say}"); continue; }
                int id = all.Count + 1; float last = 0; all.Add((say.Replace(' ', '_'), () => { last = t; GD.Print($"DEED {say}: {q.Size.Length:F2} m, {string.Join(", ", q.Deeds ?? new())} {q.Mood}"); }, 7.5f, s => { sound.Behaves(id, q, p, s - last, 1, f.Recipe); last = s; }));
            }
            return;
        }
        if (Main.Arg("fx") != null) { Words.Fill(); fx = new Fx(); AddChild(fx); sound.Hear(fx); fx.Noised += (n, q, _, size, hard) => GD.Print(FormattableString.Invariant($"NOISED {n} {q.Name} {size:F2} m {hard:F2} at {t:F2}")); foreach (var w in new[] { "wooden chair", "bottle", "barrel", "vase" }) { MeshInstance3D node = null; Making.Thing q = null; all.Add(($"fx.build.{w.Replace(' ', '_')}", () => { q = Recipes.Make(w, 3); AddChild(node = new MeshInstance3D { Mesh = Shown.Build(Shown.Work(q, 0)[1], Shown.Skin), Position = p }); fx.Build(node, q); }, 1.5f, null)); all.Add(($"fx.break.{w.Replace(' ', '_')}", () => fx.Break(node, q, p + 0.5f * q.Size.Y * Vector3.Up), 4, null)); } return; }
        foreach (var e in Examples) { if (only != null && only != e) continue; var s = Array.Find(Stuffs.All, x => x.Name == e); foreach (var d in new[] { Does.Break, Does.Fall, Does.Hit, Does.Made, Does.Roll }) for (int i = 0; i < 3; i++) { float m = Metres[i]; if (d == Does.Roll) { if (Stuffed.Of(s) != Matter.Water) all.Add(($"{e}.roll.{Stuffed.Sizes[i]}", null, 3, _ => sound.Rolls(7, s, p, m, 2 * MathF.Sqrt(m)))); } else all.Add(($"{e}.{d.ToString().ToLowerInvariant()}.{Stuffed.Sizes[i]}", () => sound.OfStuff(s, d, p, m), d == Does.Break ? 3 : 2.4f, null)); } }
    }
    public override void _Process(double dt)
    {
        t += (float)dt; fx?.Draw(eye, (float)dt); if (at >= 0 && at < all.Count && all[at].While is { } go && t < next - 0.6f) go(t); if (t < next) return; at++; if (at >= all.Count) { QuitGuard.Now(GetTree()); at = all.Count; next = 1e9f; return; } next = t + all[at].For; GD.Print(FormattableString.Invariant($"MARK {all[at].Name} {t:F3}")); all[at].Do?.Invoke();
    }
}
