using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>How each species eats (core/Body/Mover.Eat.cs).</summary>
static class EatChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; const float dt = World.Dt;
        foreach (var sp in Enum.GetValues<Species>())
        {
            var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f2.glb", sp); string who = sp.ToString().ToUpper(); (Monster m, Mover mv, Fighter f, Action go, Action<float, float> meal) New(float r)
            {
                var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var b = new Brawl(); w.Systems.Add(b); b.Enter(m, Core.Modes.Skill.Of(Core.Modes.Level.Normal), false); var mv = new Mover(rig, sp); var g = new Flat(); var f = b[0];
                void Go() { b.Step(w, dt); m.Step(w, dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, dt, f); }
                return (m, mv, f, Go, (q, side) => { float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw); m.Ate = new Monster.Meal { X = m.X + s * 0.5f * r + c * side * r, Y = m.Y, Z = m.Z + c * 0.5f * r - s * side * r, Size = q * r, Food = 7 }; m.Meals++; });
            }
            foreach (float r in new[] { 0.8f, 8 })
            {
                var (m, mv, f, go, meal) = New(r); for (int i = 0; i < 60; i++) go(); meal(0.2f, 0.15f); float near = 9, jump = 0, late = 0; int n = 0; bool came = false; Vector3 last = default; float from = 0;
                while (n < 600) { go(); n++; if (mv.Morsels == 0) break; var e = mv.Prey(0); came = true; if (n == 1) from = Vector3.Distance(e.At, e.From) / r; else jump = MathF.Max(jump, Vector3.Distance(e.At, last) / r); last = e.At; if (e.Left is > 0.05f and < 1) near = MathF.Min(near, Vector3.Distance(e.At, mv.MouthAt) / r); late = e.Left; }
                Check($"eating: {who} of {r} m takes it from where it stood to its mouth and is done with it", came && from < 0.1f && near < 0.35f && late < 0.05f && jump < 0.6f && n * dt < 4.2f && mv.Chews > 0, $"{near:F2} R from the mouth, {n * dt:F2} s, {mv.Chews} bites, at most {jump:F2} R in a picture");
            }
            {
                var (m, mv, f, go, meal) = New(3); m.In.MoveZ = 1; for (int i = 0; i < 90; i++) go(); int most = 0; float slip = 0; for (int i = 0; i < 600; i++) { if (i % 7 == 0) meal(0.15f, i % 14 == 0 ? 0.2f : -0.2f); go(); most = Math.Max(most, mv.Morsels); if (float.IsNaN(mv.MouthAt.X)) slip = 9; } for (int i = 0; i < 240; i++) go();
                Check($"eating: {who} on the run, eight meals a second: never more than three on their way, and all gone", most is > 0 and <= 3 && mv.Morsels == 0 && slip == 0, $"{most}");
                long a = 0; for (int go2 = 0; go2 < 3; go2++) { a = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 600; i++) { if (i % 7 == 0) meal(0.15f, 0.2f); mv.Update(m, new2, m.X, m.Y, m.Z, m.Yaw, 3, dt, f); } a = GC.GetAllocatedBytesForCurrentThread() - a; } Check($"eating: {who} makes no garbage", a == 0, $"{a} bytes");
            }
            if (sp == Species.Gormaul) foreach (int form in new[] { 0, 1, 2, 3 })
            {   // its forearms are rock: they come up from below, not across the face
                float r = new[] { 1.4f, 4, 20, 90 }[form]; var own = BodyChecks.Load($"{d.FullName}/assets/kaiju/gormaul_f{form}.glb", sp); var m = new Monster(sp, 0, 0, r) { Y = Island.Plate }; var mv = new Mover(own, sp); void Go() => mv.Update(m, new2, 0, m.Y, 0, 0, r, dt); for (int i = 0; i < 60; i++) Go(); m.Ate = new Monster.Meal { X = 0.1f * r, Y = m.Y, Z = 0.5f * r, Size = 0.2f * r }; m.Meals++; float elbow = 0, wrist = 0, mouth = 0, near = 9, eyes = 9; int n = 0;
                for (int i = 0; i < 400; i++) { Go(); if (mv.Morsels == 0 || mv.Prey(0).Left != 1 || Vector3.Distance(mv.Prey(0).At, mv.Prey(0).From) < 0.6f * r) continue; var l = own.Limbs[2]; var P = mv.Pose.P; if (n++ < 6) continue; elbow = P[l.Lower].Y; wrist = P[l.End].Y; var q = mv.Pose.Q[own.Head]; var mo = P[own.Head] + Vector3.Transform(own.Mouth, q); mouth = mo.Y; var eye = P[own.Head] + Vector3.Transform(new Vector3(0, 0.2f, 0.45f), q); near = MathF.Min(near, Vector3.Distance(mv.Prey(0).At, mv.MouthAt) / r); for (int k = 0; k <= 8; k++) eyes = MathF.Min(eyes, Vector3.Distance(eye, Vector3.Lerp(P[l.Lower], P[l.End], k / 8f))); }
                Check($"eating: GORMAUL of {r} m brings its hand up from below, clear of its eyes", n > 0 && elbow < wrist - 0.05f && near < 0.3f && eyes > 0.42f, $"elbow {elbow:F2}, wrist {wrist:F2}, mouth {mouth:F2} high; food {near:F2} from the mouth, forearm {eyes:F2} from the eyes");
            }
            {   // afloat it eats lying in the water: the head stays about where it was
                var m = new Monster(sp, 0, 0, 8) { Depth = 390, Y = Island.Plate }; var mv = new Mover(rig, sp); void Go() => mv.Update(m, new2, 0, m.Y, 0, 0, 8, dt); for (int i = 0; i < 240; i++) Go(); float up = mv.MouthAt.Y, most = 0; m.Ate = new Monster.Meal { X = 0, Y = m.Y + 9, Z = 5, Size = 1.6f }; m.Meals++; bool came = false; for (int i = 0; i < 240; i++) { Go(); came |= mv.Morsels > 0; most = MathF.Max(most, (mv.MouthAt.Y - up) / 8); }
                Check($"eating: {who} does not sit up in the water to eat", came && mv.Morsels == 0 && most < 0.6f, $"mouth at most {most:F2} R higher");
            }
            {
                var (m, mv, f, go, meal) = New(8); for (int i = 0; i < 60; i++) go(); meal(0.2f, 0); for (int i = 0; i < 6; i++) go(); f.Stun = 0.6f; int n = 0; while (mv.Morsels > 0 && n < 600) { go(); n++; } float q = n * dt; meal(0.01f, 0); go(); Check($"eating: {who} hurries when something hits it, and crumbs do not count", q < 1.6f && mv.Morsels == 0, $"{q:F2} s");
            }
        }
        {
            var w = new World(5); var m = w.Add(new Monster(Species.Gormaul, 0, 0, 3)); m.Y = Island.Plate; int small = w.Food.Add(FoodKind.Person, 0.1f, m.Y, 1.4f, 0, 0.4f), large = w.Food.Add(FoodKind.Car, -0.2f, m.Y, 1.5f, 0.5f, 1.2f); for (int i = 0; i < 4; i++) w.Step(); Check("eating: of two things at once the larger is shown", !w.Food.Alive[small] && !w.Food.Alive[large] && m.Ate.Food == large && m.Ate.Size == 1.2f, $"{m.Meals} noted, {m.Ate.Food}");
        }
    }
    static readonly Flat new2 = new();
}
