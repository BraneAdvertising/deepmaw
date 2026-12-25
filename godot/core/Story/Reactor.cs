using System; using System.Collections.Generic; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>What the machine says of itself.</summary>
public enum Machine { Begin, Hit, Arm, Two, Heat, Low, Three, Down, Open, Charge, Up, Shut, Melt }

/// <summary>
/// Chapter 8 (web: js/story_fission.js, js/atomic_kill.js): the finished machine comes ashore. It is kept a little bigger than the hero, so neither can swallow the other. Every knock-down opens it further: 1 armoured,
/// 2 overheating (faster, with an Atomic Breath of its own), 3 the reactor exposed: now it stays down long enough for the hero's Atomic Breath, and that ends it. After that the fallout, and two more monsters are born.
/// </summary>
public sealed class Reactor : ISystem
{
    public const float Ratio = 1.1f, LongDown = 9, Recharge = 28, MeltFor = 6.6f; public static readonly string[] Names = { "", "ARMORED", "OVERHEATING", "REACTOR EXPOSED" };
    readonly World w; readonly Monster hero; readonly Brawl b; readonly ShoreLife life; readonly Rng r; public readonly Monster Boss; public int Phase { get; private set; } = 1; public bool Melting => melt >= 0; public bool Dead { get; private set; } public int Downs { get; private set; } public int Refused { get; private set; } public event Action<Machine> Said;
    /// <summary>The reactor's blast is some seconds ago.</summary>
    public bool Over => Dead && w.Time - deadAt > 4.4f; public bool Lying => b[Boss.Id].Down > 0; public float Health => Dead ? 0 : (3 - Phase + (Lying ? 0 : b[Boss.Id].Health)) / 3f; public float LyingFor => b[Boss.Id].Down;
    /// <summary>0 under the water .. 1 up: it rises in its own shot.</summary>
    public float Rise = 0; readonly int[] ate = new int[2]; Monster foe; float cap = 1, melt = -1, deadAt, fire = 9, basic; bool was, charged; int hits; float hp = 1;
    /// <summary>What share of a blow or of the ray its armour takes. The ray reaches four times as far since the owner's first play: without this the fight took 153 s instead of 271.</summary>
    public static float Armour = 0.25f;
    public Reactor(World world, Monster m, Brawl fights, ShoreLife shore, Level level, uint seed, float angle)
    {
        w = world; hero = m; b = fights; life = shore; r = new Rng(seed ^ 0x8f15u); float d = w.Island.CoastAt(angle) + 120, x = MathF.Cos(angle) * d, z = MathF.Sin(angle) * d; Boss = w.Add(new Monster(Species.Ferrox, x, z, Ratio * m.R, MathF.Atan2(m.X - x, m.Z - z)) { GrowthMul = 0 });
        var s = Skill.Of(level is Level.Easy or Level.Normal ? Level.Easy : Level.Normal) with { Damage = level switch { Level.Easy => 0.36f, Level.Normal => 0.42f, _ => 0.46f } };   /* one step kinder than in a duel: here it has to be felled three times */ b.Enter(Boss, s, true); ate[0] = m.Eaten; foreach (var (p, l) in new[] { (Power.Ray, 1), (Power.Dash, 1), (Power.Stomp, 2), (Power.Sweep, 1), (Power.Atomic, 1) }) Boss.Powers.SetLevel(p, l); Boss.Powers.SetWait(Power.Atomic, 1e6f); basic = level switch { Level.Easy => 0.94f, Level.Normal => 1, _ => 1.04f }; Boss.SpeedMul = basic;
        for (int i = 0; i < 5; i++) hero.Powers.SetLevel((Power)i, Math.Max(hero.Powers.Level((Power)i), i switch { 1 or 2 or 4 => 2, _ => 1 }));
    }
    public void Restore(int phase) { Phase = Math.Clamp(phase, 1, 3); Downs = Phase - 1; Rise = 1; Boss.SpeedMul = basic * (Phase > 1 ? 1.06f : 1); }

    /// <summary>Two together: it stays with the one it fights until that one is down or the other is much nearer. Alone the hero.</summary>
    Monster Foe() { if (life.Friend is not { Alive: true } f) return foe = hero; if (foe is not { Alive: true } || foe != hero && foe != f) foe = life.Nearer(Boss.X, Boss.Z); var o = foe == hero ? f : hero; if (foe.Downed > 0 && o.Downed <= 0 || o.Downed <= 0 && Off(o) < 0.5f * Off(foe)) foe = o; return foe; }
    float Off(Monster m) => MathF.Sqrt((m.X - Boss.X) * (m.X - Boss.X) + (m.Z - Boss.Z) * (m.Z - Boss.Z));
    /// <summary>Online, on a guest (core/Net/AbyssNet.cs).</summary>
    internal void Tell(int phase, int downs, bool melting, bool dead) { Phase = phase; Downs = downs; Rise = 1; if (melting && melt < 0) melt = 0; else if (!melting) melt = -1; if (dead && !Dead) { Dead = true; deadAt = w.Time; } }
    void Fed(Monster m, int k) { m.Haul = Boss.Haul = 0; /* a duel off the quay, no voyage */ m.GrowthMul = life.Safe ? 0 : 0.12f; if (life.Safe) return; if (m.Eaten != ate[k]) { if (m.Eaten > ate[k] && m.Downed <= 0) b.Heal(m.Id, 0.05f); ate[k] = m.Eaten; } if (m.Powers.Cooldown(Power.Atomic) > Recharge) m.Powers.SetWait(Power.Atomic, Recharge); }
    public void Step(World _, float dt)
    {
        var mate = life.Friend is { Alive: true } fr ? fr : null; b.Open = !life.Safe; Fed(this.hero, 0); if (mate != null) Fed(mate, 1); /* this chapter is a fight: a meal heals, it hardly makes bigger */ if (life.Safe) { Boss.In = default; if (b[Boss.Id].Foe >= 0) b.Rest(Boss.Id); return; }
        if (Dead) { Boss.In = default; return; } var hero = Foe(); float size = MathF.Max(this.hero.R, mate?.R ?? 0); var a = b[Boss.Id]; Rise = 1; if (a.Foe != hero.Id && hero.Alive) { b.Fight(Boss.Id, hero.Id); if (Downs == 0) Said?.Invoke(Machine.Begin); }
        if (melt >= 0) { Boss.In = default; a.Down = MathF.Max(a.Down, 1); if ((melt += dt) >= MeltFor) { Dead = true; deadAt = w.Time; w.Emit(EventKind.Blast, Boss.X, Boss.Y + Boss.R, Boss.Z, 5.8f * Boss.R, Boss.Id); Boss.Alive = false; this.hero.Gain(0.2f * this.hero.Mass / Growth.LateBonus(this.hero.R)); mate?.Gain(0.2f * mate.Mass / Growth.LateBonus(mate.R)); b.Rest(Boss.Id); } return; }
        /* always a little bigger than the hero, never enough to swallow it */
        float to = Growth.MassOf(Ratio * size); Boss.Mass += (to - Boss.Mass) * MathF.Min(1, 1.5f * dt); Boss.Mass = Math.Clamp(Boss.Mass, Growth.MassOf(1.04f * size), Growth.MassOf(1.13f * size)); Boss.R = Growth.RadiusOf(Boss.Mass); Boss.Stomach = 0;
        /* within a phase it wins back a fifth of its health at most */
        bool down = a.Down > 0; if (!down && a.Health < hp) a.Health += Armour * (hp - a.Health); hp = down ? 1 : a.Health; if (down) cap = 1; else { cap = MathF.Min(cap, a.Health + 0.2f); if (a.Health > cap) a.Health = cap; }
        int n = b.Hits[this.hero.Id & 63] + (mate != null ? b.Hits[mate.Id & 63] : 0); if (n > hits) { hits = n; if (a.Health < 0.85f) Said?.Invoke(Machine.Hit); if (Phase == 2 && a.Health < 0.7f) Said?.Invoke(Machine.Low); if (Phase == 1 && a.Health < 0.55f) Said?.Invoke(Machine.Arm); if (Phase == 3 && a.Health < 0.5f) Said?.Invoke(Machine.Shut); }
        if (down && !was) { Downs++; Said?.Invoke(Phase >= 3 ? Machine.Open : Machine.Down); } else if (!down && was) { cap = 1; if (Phase < 3) { Phase++; Boss.SpeedMul = basic * (Phase == 2 ? 1.06f : 1.1f); Boss.Powers.SetWait(Power.Atomic, 0); fire = 6; Said?.Invoke(Phase == 2 ? Machine.Two : Machine.Three); } else Said?.Invoke(Machine.Up); } if (down && Phase >= 3 && !was) a.Down = MathF.Max(a.Down, LongDown); was = down;
        bool aims = b[this.hero.Id].Charge >= 0 || mate != null && b[mate.Id].Charge >= 0; if (aims && !charged && Phase >= 3) Said?.Invoke(Machine.Charge); charged = aims;
        /* from the second phase on it has an Atomic Breath itself: a long charge that a blow breaks */
        float dx = hero.X - Boss.X, dz = hero.Z - Boss.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (a.Charge >= 0) Boss.In.AimYaw = MathF.Atan2(dx, dz); else if (Phase >= 2 && !down && (fire -= dt) <= 0 && d > 2.2f * Boss.R && d < 7 * Boss.R && hero.Downed <= 0) { b.Fire(Boss.Id); if (a.Charge >= 0) { fire = r.Range(17, 26); Said?.Invoke(Machine.Heat); } }
        for (int i = 0; i < b.Waves; i++) { ref readonly var q = ref b.WaveAt(i); var by_ = q.By == this.hero.Id ? this.hero : mate != null && q.By == mate.Id ? mate : null; if (q.Ground || by_ == null || q.R < 3.5f * by_.R) continue; float bx = q.X - Boss.X, by = q.Y - Boss.Y - 0.6f * Boss.R, bz = q.Z - Boss.Z; if (bx * bx + by * by + bz * bz > MathF.Pow(0.4f * q.R + 0.5f * Boss.R, 2)) continue; if (Phase >= 3 && down) { melt = 0; a.Down = 2; Said?.Invoke(Machine.Melt); } else { Refused++; } }
    }

    // ------------------------------------------------------------------ the fallout: an ape in the park, a rat under the streets
    public Monster Ape { get; private set; } public Monster Rat { get; private set; } public (float X, float Y, float Z) Site => (Boss.X, Boss.Y, Boss.Z); const float Small = 0.9f, Grown = 7; int spread; float inX, inZ, way;
    public void Birth(Crossings net)
    {
        if (Ape != null) return; way = MathF.Sqrt(Boss.X * Boss.X + Boss.Z * Boss.Z); inX = -Boss.X / way; inZ = -Boss.Z / way; var T = w.Town; (float X, float Z) At(float f, float side) => (Boss.X + inX * way * f - inZ * side, Boss.Z + inZ * way * f + inX * side);
        var (ax, az) = At(0.55f, 120); float bd = 1e9f; (float X, float Z) zoo = (ax, az); if (T != null) for (float x = -700; x <= 700; x += 12) for (float z = -700; z <= 700; z += 12) { if (!T.Park(x, z) || T.Solid(x, w.Island.HeightAt(x, z) + 1, z)) continue; bool free = true; foreach (var q in T.Trees) free &= (q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z) > 120; if (!free) continue; float d = (x - ax) * (x - ax) + (z - az) * (z - az); if (d < bd) { bd = d; zoo = (x, z); } }
        var (sx, sz) = At(0.6f, -160); int c = net.Column(sx), j = net.Row(sz); (float X, float Z) sewer = (net.X(c), net.Z(j)); bd = 1e12f; float down = 0; for (int q = -3; q <= 3; q++) for (int p = -3; p <= 3; p++) if (net.Open(c + p, j + q)) { float x = net.X(c + p), z = net.Z(j + q), d = (x - sx) * (x - sx) + (z - sz) * (z - sz); for (int k = 0; k < 4; k++) { float turn = k * MathF.PI / 2, much = d + 3e4f * Shut(x, z, turn, 0.1f, 0.4f, 7) + 9e4f * (1 - MathF.Cos(turn - MathF.Atan2(Boss.X - x, Boss.Z - z))) /* towards the sea, where the evening sun is */; if (much < bd && (x - zoo.X) * (x - zoo.X) + (z - zoo.Z) * (z - zoo.Z) > 100 * 100) { bd = much; sewer = (x, z); down = turn; } } }
        float up = MathF.Atan2(Boss.X - zoo.X, Boss.Z - zoo.Z), best = 1e9f, face = up; for (int k = 0; k < 9; k++) { float o = (k + 1) / 2 * (k % 2 == 0 ? 1 : -1) * MathF.PI / 8, much = MathF.Abs(o) + 0.25f * Shut(zoo.X, zoo.Z, up + o, 0.3f, 0.55f, 6); if (much < best) { best = much; face = up + o; } }
        /* how much of the lens's way in its shot (Scenes.Fallout) lies in or behind houses, for one who stands here full grown and looks that way */
        int Shut(float x, float z, float yaw, float a0, float a1, float far) { if (T == null) return 0; int n = 0; float y = w.Island.HeightAt(x, z) + 0.9f * Grown; for (int i = 0; i <= 3; i++) { float a = yaw + Num.Lerp(a0, a1, i / 3f); for (float d = 0.8f * Grown; d <= (far + 0.5f) * Grown; d += 2) if (T.Solid(x + MathF.Sin(a) * d, y, z + MathF.Cos(a) * d)) n++; } return n; }
        /* a guest may have them already, from the snapshot */ Monster Make(Species s, (float X, float Z) p, float yaw) => w.Monsters.Find(m => m.Species == s && !m.IsPlayer) ?? w.Add(new Monster(s, p.X, p.Z, Small, yaw) { GrowthMul = 0 }); Ape = Make(Species.Gormaul, zoo, face); Rat = Make(Species.Skritch, sewer, down); hero.Yaw = hero.PrevYaw = MathF.Atan2(inX, inZ);
        /* no bus drives past before the lens */ var F = w.Food; for (int i = 0; i < F.Count; i++) if (F.Alive[i] && (FoodKind)F.Kind[i] is (FoodKind.Car or FoodKind.Truck or FoodKind.Police)) foreach (var q in new[] { zoo, sewer }) if ((F.X[i] - q.X) * (F.X[i] - q.X) + (F.Z[i] - q.Z) * (F.Z[i] - q.Z) < 130 * 130) F.Remove(i);
    }
    /// <summary>Once a picture while that scene runs: the blast spreads over the city, then each of them grows eightfold in its shot.</summary>
    public void Fallout(int shot, float t)
    {
        if (Ape == null) return; if (shot == 0 && spread < 1 && t > 1.4f) { spread++; float f = 0.2f /* near the shore: a second one inland burnt the next picture out to white */, x = Boss.X + inX * way * f, z = Boss.Z + inZ * way * f; w.Emit(EventKind.Blast, x, w.Island.HeightAt(x, z) + 20, z, 130, Boss.Id); }
        if (shot >= 1) Grow(Ape, shot > 1 ? 1 : (t - 1.8f) / 3.4f); if (shot >= 2) Grow(Rat, shot > 2 ? 1 : (t - 1.8f) / 3.4f);
    }
    static void Grow(Monster m, float u) { m.R = m.PrevR = m.PeakR = Small * MathF.Pow(Grown / Small, Num.Clamp01(u)); m.Mass = Growth.MassOf(m.R); m.Form = Growth.Form(m.R); }
}
