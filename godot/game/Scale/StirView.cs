using System; using System.Collections.Generic;
using Deepmaw.Core; using Deepmaw.SeaModels; using Godot;

namespace Deepmaw;

/// <summary>What stirs in the seas of a giant (core/Sea/Herds.cs): the herds of whales with the models of SeaCast, and the islands with a fire in them, which smoke all day and break out when a giant comes near. Only pictures; nothing here changes the rules.</summary>
public partial class StirView : Node3D
{
    const int Most = 8, Burning = 6; static readonly string[] Kinds = { "sperm_whale", "humpback", "blue_whale", "orca" };
    readonly World w; readonly Herds h; Fx fx; Splashes splash;
    sealed class Body { public SeaAnimal It; public string Kind; public int Seen; } readonly Dictionary<int, Body> on = new(); readonly Dictionary<string, Stack<Body>> spare = new(); readonly List<int> gone = new(); int frame;
    readonly int[] best = new int[Most]; readonly float[] key = new float[Most]; readonly bool[] air; readonly float[] blow;
    readonly int[] fire = new int[Burning]; readonly float[] near = new float[Burning]; readonly float[] heat, puff, bomb;
    struct Gulp { public int Whale; public Monster To; public Vector3 From; public float Yaw, T; } readonly List<Gulp> gulps = new();
    readonly RandomNumberGenerator dice = new() { Seed = 5 };
    /// <summary>A giant whale strikes the water (false), or a mountain breaks out (true): where, how large.</summary>
    public event Action<Vector3, float, bool> Struck;
    public int Shown => on.Count; public int Awake { get; private set; }
    public StirView() { }
    public StirView(World world) { w = world; h = w.Isles.Herds; air = new bool[h.All.Count]; blow = new float[h.All.Count]; heat = new float[h.Fires.Count]; puff = new float[h.Fires.Count]; bomb = new float[h.Fires.Count]; }
    public void With(Fx effects, Splashes water) { fx = effects; splash = water; }

    public void Apply(SimEvent e, Monster to) { for (int i = 0; i < h.All.Count; i++) if (h.All[i].Food == e.Target) { var p = h.Place(i, w.Time); gulps.Add(new Gulp { Whale = i, To = to, From = new Vector3(p.X, p.Y, p.Z), Yaw = p.Yaw }); return; } }
    public void Follow(Camera3D cam, float hero, float dt)
    {
        splash?.Sea?.Least(hero > 1000 ? 1e9f : hero > 260 ? 460 : 0); frame++; var eye = cam.GlobalPosition; var to = -cam.GlobalBasis.Z; if (hero > 60) { Whales(eye, to, hero, dt); Fires(eye, dt); }
        for (int k = gulps.Count - 1; k >= 0; k--)
        {
            var g = gulps[k]; g.T += dt / 0.8f; gulps[k] = g; if (g.T >= 1) { gulps.RemoveAt(k); continue; } var m = g.To; float up = g.T * g.T * (3 - 2 * g.T); var mouth = new Vector3(m.X + MathF.Sin(m.Yaw) * 0.7f * m.R, m.Y + 1.7f * m.R, m.Z + MathF.Cos(m.Yaw) * 0.7f * m.R); Put(g.Whale, g.From.Lerp(mouth, up) + Vector3.Up * MathF.Sin(g.T * MathF.PI) * 0.4f * m.R, g.Yaw, 0.9f * MathF.Sin(g.T * MathF.PI), 1 - 0.75f * up * up, 1);
        }
        gone.Clear(); foreach (var (id, b) in on) if (b.Seen != frame) gone.Add(id); foreach (int id in gone) { var b = on[id]; on.Remove(id); Rest(b, true); if (!spare.TryGetValue(b.Kind, out var s)) spare[b.Kind] = s = new(); s.Push(b); }
    }
    void Whales(Vector3 eye, Vector3 to, float hero, float dt)
    {
        int n = 0; for (int i = 0; i < h.All.Count; i++)
        {   // the eight that look largest
            var a = h.All[i]; if (a.Size < 0.12f * hero || a.Food >= 0 && !w.Food.Alive[a.Food]) continue; float x = a.Food >= 0 ? w.Food.X[a.Food] : a.X, z = a.Food >= 0 ? w.Food.Z[a.Food] : a.Z, dx = x - eye.X, dz = z - eye.Z, d = MathF.Sqrt(dx * dx + dz * dz + eye.Y * eye.Y); if (d > 75 * a.Size + 4 * a.A || (dx * to.X - eye.Y * to.Y + dz * to.Z) < 0.35f * d - 4 * a.Size) continue;
            float q = d / a.Size; if (n == Most && q >= key[n - 1]) continue; int k = n < Most ? n++ : Most - 1; while (k > 0 && key[k - 1] > q) { key[k] = key[k - 1]; best[k] = best[k - 1]; k--; } key[k] = q; best[k] = i;
        }
        for (int k = 0; k < n; k++)
        {
            int i = best[k]; var a = h.All[i]; var p = h.Place(i, w.Time); var at = new Vector3(p.X, p.Y, p.Z); Put(i, at, p.Yaw, p.Pitch, 1, p.Haste); if (key[k] > 45 || splash == null) continue; bool up = p.Y > 0.12f * a.Size; float s = MathF.Sin(p.Yaw), c = MathF.Cos(p.Yaw);
            if (up != air[i]) { air[i] = up; splash.Burst(p.X + s * a.Size, p.Z + c * a.Size, (up ? 0.22f : 0.42f) * a.Size, up ? 0.8f : 1.1f); if (!up) Struck?.Invoke(at, a.Size, false); }
            if (up) continue; if (k < 4) splash.Sea?.Foam(p.X - s * 1.3f * a.Size, p.Z - c * 1.3f * a.Size, (0.16f + 0.14f * p.Haste) * a.Size, 0.5f + 0.4f * p.Haste);
            if ((blow[i] -= dt) <= 0) { blow[i] = dice.RandfRange(5, 9); fx?.Spout(new Vector3(p.X + s * a.Size, 0.2f * a.Size, p.Z + c * a.Size), 0.8f * a.Size); }
        }
    }
    void Put(int i, Vector3 p, float yaw, float pitch, float share, float haste)
    {
        string kind = Kinds[(i * 7 + 3) % Kinds.Length]; if (!on.TryGetValue(i, out var b)) { if (!SeaAnimal.Ready(kind)) return; if (spare.TryGetValue(kind, out var s) && s.Count > 0) b = s.Pop(); else { b = new Body { Kind = kind, It = new SeaAnimal(kind) }; AddChild(b.It); foreach (var m in SeaAnimal.Levels(b.It)) if (m != null) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } on[i] = b; Rest(b, false); }
        { float x = p.X - Ball.At.X, z = p.Z - Ball.At.Y; p.Y -= 0.5f * (float)Ball.K * (x * x + z * z); }   /* the Earth is round: the sea out there lies lower (shaders/look/ball.gdshaderinc) */
        b.Seen = frame; float k = Herds.Long * h.All[i].Size * share / b.It.Length, cp = MathF.Cos(pitch); var to = new Vector3(MathF.Sin(yaw) * cp, MathF.Sin(pitch), MathF.Cos(yaw) * cp); var side = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)); b.It.Transform = new Transform3D(new Basis(side, side.Cross(to), -to).Scaled(Vector3.One * k), p); b.It.Grown(0.5f * k); b.It.Effort = 0.35f + 0.5f * haste;
    }
    static void Rest(Body b, bool rest) { b.It.Visible = !rest; if (b.It.Player is { } p) p.ProcessMode = rest ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit; }
    void Fires(Vector3 eye, float dt)
    {
        int n = 0; for (int i = 0; i < h.Fires.Count; i++)
        {
            var f = h.Fires[i]; bool there = w.Isles.There(f.Food), wakes = false; if (there) foreach (var m in w.Monsters) wakes |= m.Alive && f.Wakes(m.X, m.Z, m.R); if (wakes && heat[i] <= 0) Struck?.Invoke(new Vector3(f.X, f.Y, f.Z), f.Size, true); heat[i] = there ? Num.Clamp01(heat[i] + dt * (wakes ? 0.6f : -0.09f)) : 0;
            if (!there) continue; float d = eye.DistanceTo(new Vector3(f.X, f.Y, f.Z)) / f.Size; if (d > 40) continue; d *= 1 - 0.7f * heat[i]; /* one that has broken out keeps its smoke */ if (n == Burning && d >= near[n - 1]) continue; int k = n < Burning ? n++ : Burning - 1; while (k > 0 && near[k - 1] > d) { near[k] = near[k - 1]; fire[k] = fire[k - 1]; k--; } near[k] = d; fire[k] = i;
        }
        Awake = 0; if (fx == null) return; for (int k = 0; k < n; k++)
        {
            int i = fire[k]; var f = h.Fires[i]; float hot = heat[i], s = MathF.Min(f.Size, 9000); var at = new Vector3(f.X, f.Y, f.Z); if (hot > 0.05f) Awake++;
            if ((puff[i] -= dt) <= 0) { puff[i] = Num.Lerp(0.8f, 0.11f, hot); fx.Crater(at, s, hot); }
            if (hot > 0.3f && near[k] < 14 && (bomb[i] -= dt) <= 0) { bomb[i] = dice.RandfRange(0.15f, 0.5f); fx.Bomb(at, s); }
        }
    }
}
