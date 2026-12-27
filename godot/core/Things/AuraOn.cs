using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;

/// <summary>What the qualities of made things (core/Things/Aura.cs) do to a monster that comes near one: once in some seconds for each thing, weaker the more often it has met the same. Told on the screen in the words of the table.</summary>
public sealed partial class Maker
{
    /// <summary>What a monster has caught: which quality, until when (World.Time).</summary>
    public sealed class Ill { public readonly float[] Until = new float[32]; public bool Has(Airy a, float now) => Until[System.Numerics.BitOperations.TrailingZeroCount((uint)a)] > now; }
    readonly Dictionary<int, Ill> ills = new(); readonly Dictionary<(int, int), float> passed = new(); readonly HashSet<Airy> told2 = new();
    /// <summary>For the picture: has this monster caught that, and is it not over?</summary>
    public bool Caught_(int monster, Airy a) => ills.TryGetValue(monster, out var i) && i.Has(a, World.Time);
    void Auras(float dt)
    {
        float now = World.Time; foreach (var m in All)
        {
            var b = m.Body; var airs = b.Thing.Airs; if (airs == 0 || b.Gone || b.Piece || m.Waits || m.ActFor > 0 || b.Age < 0.8f) continue; /* also in the hands of its maker: what is light comes right into them */ if (m.By >= 0 && b.Age < 1.2f && told2.Add(airs) && now - LineAt > 2) Tells(Aura.Tells(airs));
            foreach (var q in Moods)
            {
                var a = q.Hunter.M; if (q.Off || q.Trapped || !a.Alive || a.Downed > 0) continue; V c = b.Centre; float dx = a.X - c.X, dz = a.Z - c.Z, l = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f, d = l - 0.62f * a.R - b.Reach; if (d > 9 || c.Y > a.Y + 3 * a.R + 3 || passed.TryGetValue((b.Id, a.Id), out float next) && now < next) continue;
                foreach (var air in Aura.Each(airs))
                {
                    var g = Aura.Gives(air); if (g.Cost <= 0 || d > g.Reach) continue; float k = Fresh(q, Effect.Watch, m.Word); if (k < 0.25f) continue; passed[(b.Id, a.Id)] = now + 5; if (Shared && Game.Follows) { Catch(a.Id, air, now + g.Seconds); break; }
                    var e = air switch { Airy.Venom or Airy.Frail or Airy.Dust => Effect.Sick, Airy.Heat => Effect.Fire, Airy.Blast => Effect.Crush, _ when g.Gaze > 0 => Effect.Watch, _ when g.Push != 0 => Effect.Push, Airy.Ghost or Airy.Dread or Airy.Fear => Effect.Scare, _ => Effect.Hold }; float p = Feel(q, e, m, 0.6f, g.Cost); Tells($"{Cap(Called(m))}: the monster {g.Says}"); if (g.Seconds > 0) Catch(a.Id, air, now + g.Seconds * k);
                    if (g.Gaze > 0 && Game.Open && q.Gaze <= 0 && q.Stuck <= 0 && !q.Hunter.Played) { q.Gaze = g.Gaze * k; q.show = m; } if (g.Push != 0) { float v = g.Push * k / MathF.Max(1, 0.35f * a.R); a.KnockX += dx / l * v; a.KnockZ += dz / l * v; if (g.Push >= 5) fight.Stagger(a.Id, 0.4f); } if (g.Forgets && q.Hunter.State is Hunt.Chase or Hunt.Stare) Game.Forget(q.Hunter);
                    if (g.Trips) { if (p > 0.35f) fight.Topple(a.Id, 0.6f * k, dx / l, dz / l); else fight.Stagger(a.Id, 0.5f); } if (air == Airy.Blast) { World.Emit(EventKind.Boom, c.X, c.Y, c.Z, MathF.Min(1.5f, 0.4f + 0.3f * b.Reach), -1); if (Things.Strike(b, c, 1e6f) < 2) b.Gone = true; } break;   /* one at a time: the next one in its turn */
                }
            }
        }
        foreach (var q in Moods) if (ills.TryGetValue(q.Hunter.M.Id, out var ill)) { float slow = 1; for (int i = 0; i < 32; i++) if (ill.Until[i] > now) { var g = Aura.Gives((Airy)(1u << i)); slow = MathF.Min(slow, g.Slow); if (!(Shared && Game.Follows)) q.Nerve -= g.Drain * dt; } if (slow < 1 && !q.Off) { var a = q.Hunter.M; a.In.MoveX *= slow; a.In.MoveZ *= slow; } }
    }
    /// <summary>As the maker said it, if that was short: "venomous snake", not "snake".</summary>
    static string Called(Made m) { string q = (m.Text ?? "").Trim(); foreach (string a in new[] { "a ", "an ", "the ", "my " }) if (q.StartsWith(a, StringComparison.OrdinalIgnoreCase)) { q = q[a.Length..]; break; } return q.Length is > 0 and < 28 ? q : m.Word; }
    void Catch(int who, Airy a, float until) { if (!ills.TryGetValue(who, out var i)) ills[who] = i = new Ill(); int k = System.Numerics.BitOperations.TrailingZeroCount((uint)a); i.Until[k] = MathF.Max(i.Until[k], until); }
}
