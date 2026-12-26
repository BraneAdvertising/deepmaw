using System; using System.IO; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A giant that turns stands beside its place in the rules, over the foot that carries it (Mover.Update). A blow begun in the middle of the turn must land where the eye sees it, and no body may stand in a house front.</summary>
static class AsideChecks
{
    public static void Run()
    {
        string root = BodyChecks.Root(); if (root == null) return;
        foreach (var sp in Enum.GetValues<Species>())
        {
            float worst = 0, before = 0; string at = ""; int hits = 0; foreach (float r in new[] { 1, 5, 20, 60f }) foreach (string what in new[] { "bite", "sweep", "ray" }) foreach (float late in new[] { 0.35f, 0.6f, 0.85f })
            {
                var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var b = new Brawl { Claws = false }; w.Systems.Add(b); var m = w.Add(new Monster(sp, 0, 0, r) { IsPlayer = true }); float way = MathF.PI * late * 0.95f, d = 0.8f * Tuning.Reach(r, r);
                var v = w.Add(new Monster(sp == Species.Gormaul ? Species.Ferrox : Species.Gormaul, MathF.Sin(way) * d, MathF.Cos(way) * d, r, way + MathF.PI)); b.Enter(m, Skill.Of(Level.Normal), false); b.Enter(v, Skill.Of(Level.Normal), false); m.Powers.SetLevel(Power.Sweep, 3); m.Powers.SetLevel(Power.Ray, 3); var mv = new Mover(rig, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; bool struck = false; float most = 0; int since = 0;
                for (int i = 0; i < 1500; i++)
                {
                    m.In = default; v.In = default; bool on = i > 120; if (on && !struck) { m.In.MoveX = 0.001f; m.In.MoveZ = -1; } if (on && !struck && m.Yaw > way - 0.1f) struck = true; if (struck) { since++; if (what == "bite") m.In.Bite = since < 3; else if (what == "sweep") m.In.Sweep = since < 3; else { m.In.Breath = true; m.In.AimYaw = way; } }
                    w.Step(); w.Events.Clear(); foreach (var q in w.Monsters) { q.Air = false; q.Depth = 0; q.Y = Island.Plate; } b[1].Health = 1; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, b[0]); if (!struck) { most = MathF.Max(most, mv.Aside); continue; } if (since == 1) before = MathF.Max(before, mv.Aside);
                    bool hit = what switch { "bite" => b[0].Attack != Attack.None && b[0].Phase != Phase.Reach, "sweep" => b[0].SweepT >= b[0].SweepWind, _ => b[0].Beam.Lit }; if (hit) { hits++; if (mv.Aside > worst) { worst = mv.Aside; at = $"{what} at R {r}, {since / 60f:F2} s after the button"; } break; } if (since > 400) break;
                }
            }
            Check($"aside: {sp.ToString().ToUpper()} strikes out of a turn where the eye sees it, R 1 to 60", worst < 0.2f && hits >= 24, $"{hits} blows of 36 came; drawn beside its place in the rules {before:F2} R at the button, {worst:F2} R at worst when it lands (0.2; {at})");
        }
        {   // close to the houses of the real town: the same turn, once on ground that knows the walls, once on ground that does not
            float with = 0, without = 0, far = 0; int places = 0, tried = 0; foreach (var sp in Enum.GetValues<Species>())
            {
                var w = new World(7); Populate.Town(w); w.Breaking = null; const float r = 5f; var m = w.Add(new Monster(sp, 0, 0, r) { IsPlayer = true }); var rig = BodyChecks.Load($"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp);
                float In(float x, float z) { float ax = x, az = z; m.Walls(w, ref ax, ref az); return MathF.Sqrt((ax - x) * (ax - x) + (az - z) * (az - z)) / r; }
                for (int k = 0; k < 8; k++)
                {
                    var o = w.Town.Buildings[(k * 131 + 17) % w.Town.Buildings.Count]; float side = k * 0.8f; m.X = o.X + 45 * MathF.Sin(side); m.Z = o.Z + 45 * MathF.Cos(side); for (int i = 0; i < 300; i++) { float x = m.X + (o.X - m.X) * 0.02f, z = m.Z + (o.Z - m.Z) * 0.02f; m.Walls(w, ref x, ref z); m.X = x; m.Z = z; } m.PrevX = m.X; m.PrevZ = m.Z; m.Vx = m.Vz = 0; m.Y = m.PrevY = w.Island.HeightAt(m.X, m.Z); places++;
                    var one = new Mover(rig, sp); var two = new Mover(rig, sp); var a = new WorldGround(w.Island, w, m); var b = new WorldGround(w.Island); float to = m.Yaw + 3;
                    for (int i = 0; i < 260; i++)
                    {
                        m.In = default; if (i > 60 && i < 150) { m.In.MoveX = MathF.Sin(to); m.In.MoveZ = MathF.Cos(to); } w.Step(); w.Events.Clear(); one.Update(m, a, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); two.Update(m, b, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < 60) continue; float own = In(m.X, m.Z); if (own > 0.001f) continue; /* the rules themselves stand in it */ tried++;
                        far = MathF.Max(far, two.Aside); with = MathF.Max(with, In(m.X + one.Shift.X * r, m.Z + one.Shift.Y * r) - own); without = MathF.Max(without, In(m.X + two.Shift.X * r, m.Z + two.Shift.Y * r) - own);
                    }
                }
            }
            Check("aside: nobody goes over into the front of a house that does not break", with < 0.05f && without > 0.1f && tried > 2000, $"{tried} pictures at {places} places at walls, R 5: {with:F2} R into the wall at worst, {without:F2} R if the walls were not asked (it goes over {far:F2} R at most)");
        }
    }
}
