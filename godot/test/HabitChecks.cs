using System; using System.IO; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>What a monster does with nothing to do (core/Body/Mover.Moods.cs), and whom its eyes follow.</summary>
static class HabitChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; const float dt = World.Dt;
        foreach (var sp in Enum.GetValues<Species>())
        {
            var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f2.glb", sp); (Monster m, Mover mv, Fighter f, Action go) New()
            {
                var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, 8)); var b = new Brawl(); w.Systems.Add(b); b.Enter(m, Core.Modes.Skill.Of(Core.Modes.Level.Normal), false); var mv = new Mover(rig, sp); var g = new Flat(); var f = b[0];
                return (m, mv, f, () => { b.Step(w, dt); m.Step(w, dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, 8, dt, f); });
            }
            float first = -1, over = -1; { var (m, mv, f, go) = New(); for (int i = 0; i < 60 * 25; i++) { go(); if (first < 0 && mv.Bored > 0.5f) first = i * dt; if (first >= 0 && over < 0 && mv.Bored == 0) over = i * dt; } }
            float key, blow; { var (m, mv, f, go) = New(); while (mv.Bored < 0.9f) go(); m.In.MoveZ = 1; int n = 0; while (mv.Bored > 0 && n < 600) { go(); n++; } key = n * dt; } { var (m, mv, f, go) = New(); while (mv.Bored < 0.9f) go(); f.HurtAt = 99; m.KnockX = 10; int n = 0; while (mv.Bored > 0 && n < 600) { go(); n++; } blow = n * dt; }
            Check($"habit: {sp.ToString().ToUpper()} grows bored after six seconds, for a while, and drops it for a key or a blow", first is > 6 and < 8.5f && over > first + 2 && over < first + 14 && key < 0.4f && blow < 0.4f, $"from {first:F1} to {over:F1} s, gone {key:F2} s after a key, {blow:F2} s after a blow");
            {   // struck down it falls away from the blow: its back ends up on the side it was pushed to
                System.Numerics.Vector3 Up(float push, float ahead) { var (m, mv, f, go) = New(); for (int i = 0; i < 60; i++) go(); m.KnockX = push * 8; m.KnockZ = ahead * 8; f.FallTime = f.Fall = Tuning.FallTime(sp, 8); f.Down = 5; for (int i = 0; i < 120; i++) go(); return System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitY, mv.Pose.Q[rig.Hips]); }
                bool tower = sp == Species.Ferrox; /* it goes over on its back or its face and only leans to that side */ float l = Up(3, 0).X, r2 = Up(-3, 0).X, least = tower ? 0.2f : 0.5f; if (tower) { float back = Up(0, -3).Z, face = Up(0, 3).Z; Check("habit: FERROX struck from the front lies on its back, from behind on its face", back < -0.8f && face > 0.8f, $"{back:F2} and {face:F2}"); } Check($"habit: {sp.ToString().ToUpper()} falls away from the blow", l > least && r2 < -least, $"{l:F2} and {r2:F2}");
            }
            { var (m, mv, f, go) = New(); for (int i = 0; i < 60; i++) go(); float Look() { var q = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitZ, mv.Pose.Q[rig.Head]); return MathF.Atan2(q.X, q.Z) * 57.3f; } for (int i = 0; i < 180; i++) { mv.Watch(new(m.X + 40, m.Y + 14, m.Z + 30)); go(); } float left = Look(); for (int i = 0; i < 180; i++) { mv.Watch(new(m.X - 40, m.Y + 14, m.Z + 30)); go(); } Check($"habit: {sp.ToString().ToUpper()} follows a rival with its head", left > 20 && Look() < -20, $"{left:F0} and {Look():F0} degrees"); }
        }
    }
}
