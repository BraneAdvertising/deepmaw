using System; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>What one blow of a person does, counted: `-- feel`. Stop: pictures (60 a second) the world stands still (game/Camera/KnockOut.cs: 0.02 + 0.1 x force, ten pictures for a blow into an opening). Way: how far the struck one is pushed in the half second after the touch and in all, in its own radii. Answer: seconds until it has moved a tenth of a radius. Health: what the bar loses.</summary>
static class Feel
{
    public static void Print()
    {
        foreach (float r in new[] { 1f, 8, 20, 100 }) foreach (var s in Enum.GetValues<Species>()) foreach (string act in new[] { "key", "leap", "sweep" })
                {
                    var w = new World(3); var b = new Brawl(); w.Systems.Add(b); var foe = s == Species.Gormaul ? Species.Deepmaw : Species.Gormaul; Monster New(Species q, float z, float yaw, bool me) => w.Add(new Monster(q, 0, z, 0.8f * r, yaw) { IsPlayer = me, R = r, PeakR = r, Mass = Growth.MassOf(r), Form = Growth.Form(r) }); var A = New(s, r, 0, true); var V = New(foe, r + (act == "leap" ? 3 : 1.7f) * r, MathF.PI, false); foreach (var p in new[] { Power.Sweep, Power.Dash }) A.Powers.SetLevel(p, 1); b.Enter(A, Skill.Of(Level.Normal), false); b.Enter(V, Skill.Of(Level.Normal), true); /* it has no foe and stands still */
                    int n = 0; float touch = -1, answer = -1, force = 0, x0 = 0, z0 = 0, half = 0, all = 0, hp = 1, wait = 0; for (int i = 0; i < 60 * 7; i++)
                    {
                        A.In = default; V.In = default; if (i == 5) { if (act == "key") A.In.Bite = true; else if (act == "leap") { A.In.Dash = true; A.In.MoveZ = 1; } else A.In.Sweep = true; } int had = b[1].Hurts; float hp0 = b[1].Health; w.Step(); w.Events.Clear(); if (touch < 0 && b[1].Hurts > had) { touch = w.Time; force = b[1].HurtForce; x0 = V.X; z0 = V.Z; hp = hp0; wait = w.Time - 6 / 60f; } if (touch < 0) continue; n++;
                        float way = MathF.Sqrt((V.X - x0) * (V.X - x0) + (V.Z - z0) * (V.Z - z0)) / r; if (answer < 0 && way > 0.1f) answer = w.Time - touch; if (n == 30) { half = way; hp -= b[1].Health; } all = MathF.Max(all, way); if (n > 90) break;
                    }
                    Console.WriteLine(touch < 0 ? $"R {r,3} {s,-8} {act,-5} no hit" : $"R {r,3} {s,-8} {act,-5} key to hit {wait:F2} s | stop {60 * (force < 0.3f ? 0 : 0.02f + 0.1f * force):F0} pictures, force {force:F2} | moved {half:F2} R in half a second, {all:F2} in all, first tenth after {(answer < 0 ? "never" : $"{answer:F2} s")} | bar {100 * hp:F0} %");
                }
    }
}
