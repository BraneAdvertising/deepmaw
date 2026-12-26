using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Tells the shaders how much sky each place of the town sees: the light of the sky does not reach the foot of a canyon of houses as it does a roof (core/Tools/SkyShareMap.cs, shaders/look/sky_share.gdshaderinc). What the engine does by itself (SSAO)
/// ends after two metres. Made anew when houses have fallen, by another thread. Two reads of a small picture for each point of the picture, on every level.</summary>
public partial class SkyShare : Node
{
    const int N = 256; readonly World w; SkyShareMap map; ImageTexture pic; Task<Image> work; float wait; long was = -1; bool on; public static float Strength = Main.ArgF("sky", 1);
    public SkyShare() { }
    public SkyShare(World w) { this.w = w; }
    public override void _Ready()
    {
        if (w?.Town == null || Strength <= 0) return; float side = 0, x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; var t = w.Town; for (int i = 0; i < t.Here; i++) { var b = t.Buildings[i]; x0 = Mathf.Min(x0, b.X); x1 = Mathf.Max(x1, b.X); z0 = Mathf.Min(z0, b.Z); z1 = Mathf.Max(z1, b.Z); } if (t.Here == 0) return;
        side = Mathf.Max(x1 - x0, z1 - z0) + 300; map = new SkyShareMap(N, (x0 + x1) / 2, (z0 + z1) / 2, side, w.Island.HeightAt); was = Count(); pic = ImageTexture.CreateFromImage(Make()); RenderingServer.GlobalShaderParameterSet(Names.Of("look_heights"), pic); Walls(x0, x1, z0, z1); on = true; now = this; RenderingServer.GlobalShaderParameterSet(Names.Of("look_heights_at"), new Vector4(map.X, map.Z, 1 / side, Strength));
    }
    // ---- how far the next wall is: the dark at the foot of the houses (core/Tools/WallMap.cs, shaders/look/contact.gdshaderinc)
    WallMap walls; ImageTexture near; Task<Image> build; long stood; float pause; static readonly float Foot = Main.ArgF("foot", 1);
    void Walls(float x0, float x1, float z0, float z1)
    {
        walls = new WallMap(2048, (x0 + x1) / 2, (z0 + z1) / 2, Mathf.Max(x1 - x0, z1 - z0) + 80); stood = Standing(); near = ImageTexture.CreateFromImage(Outline(Outlines())); RenderingServer.GlobalShaderParameterSet(Names.Of("look_walls"), near); RenderingServer.GlobalShaderParameterSet(Names.Of("look_walls_at"), new Vector4(walls.X, walls.Z, 1 / walls.Side, Foot));
    }
    /// <summary>Changes only when a house has lost another quarter of itself, or has gone.</summary>
    long Standing() { long n = 17; var t = w.Town; for (int i = 0; i < t.Here; i++) if (t.Buildings[i].Down > 0) n += 100000 + i; foreach (var (i, h) in t.Opened) if (h.Whole > 0) n += (4 - 4 * h.Count / h.Whole) * 1000003L * (i + 1); return n; }
    /// <summary>What touches the ground of each house, gathered here because the houses change; painted by another thread.</summary>
    System.Collections.Generic.List<Vector4> Outlines()
    {
        var l = new System.Collections.Generic.List<Vector4>(); var t = w.Town; soft.Clear(); for (int i = 0; i < t.Here; i++)
        {
            var b = t.Buildings[i]; if (b.Down > 0) continue; float left = t.Opened.TryGetValue(i, out var h) && h.Whole > 0 ? (float)h.Count / h.Whole : 1; void Add(float x0, float z0, float x1, float z1) { l.Add(new(b.X + x0, b.Z + z0, b.X + x1, b.Z + z1)); soft.Add(left > .7f ? 0 : 1 - left); } float x = b.W / 2, z = b.D / 2;
            if (Core.Kind.Of(b.Shape) is { } k) { float kx = b.W / k.W, kz = b.D / k.D; foreach (var q in k.Blocks) if (q.Y0 < 1) Add(q.X0 * kx, q.Z0 * kz, q.X1 * kx, q.Z1 * kz); }
            else if (b.Shape == 2) { Add(-x, -z, .1f * x, z); Add(.1f * x, -z, x, .04f * z); } else if (b.Shape == 4) { Add(-x, -.72f * z, x, .72f * z); Add(-.72f * x, -z, .72f * x, z); } else Add(-x, -z, x, z);
        }
        return l;
    }
    readonly System.Collections.Generic.List<float> soft = new();
    Image Outline(System.Collections.Generic.List<Vector4> l) { walls.Clear(); for (int i = 0; i < l.Count; i++) walls.Box(l[i].X, l[i].Y, l[i].Z, l[i].W, soft[i]); return Image.CreateFromData(walls.N, walls.N, false, Image.Format.R8, walls.Far); }
    void Stand(float dt)
    {
        if (build is { IsCompleted: true }) { if (build.IsCompletedSuccessfully) { near.Update(build.Result); build.Result.Dispose(); } build = null; } if ((pause -= dt) > 0 || build != null) return; pause = 1; long n = Standing(); if (n == stood) return; stood = n; var l = Outlines(); build = Crew.Run(() => Outline(l));
    }
    public override void _ExitTree() { if (now == this) now = null; if (on) RenderingServer.GlobalShaderParameterSet(Names.Of("look_walls_at"), Vector4.Zero); if (on) RenderingServer.GlobalShaderParameterSet(Names.Of("look_heights_at"), Vector4.Zero); }
    static SkyShare now; /// <summary>How much sky there is over a place: 1 in the open.</summary>
    public static float At(Vector3 p, float reach = 26) => now is { on: true } s ? s.map.Share(p.X, p.Y, p.Z, reach) : 1;
    /// <summary>Lies this small thing in the shade of a house?</summary>
    public static bool Dark(float x, float y, float z, Vector3 sun) => now is { on: true } s && s.map.Dark(x, y, z, sun.X, sun.Y, sun.Z);
    /// <summary>Stands this body in the shade of houses, 0..1?</summary>
    public static float Shaded(Vector3 p, float r, Vector3 sun) => now is { on: true } s ? s.map.Shaded(p.X, p.Y, p.Z, r, sun.X, sun.Y, sun.Z) : 0;
    long Count() { long n = w.Town.Opened.Count; for (int i = 0; i < w.Town.Here; i++) if (w.Town.Buildings[i].Down > 0) n += 100000; foreach (var h in w.Town.Opened.Values) n += h.Version / 8 * 1000003L; return n; }
    void Boxes() { map.Clear(); var t = w.Town; for (int i = 0; i < t.Here; i++) { var b = t.Buildings[i]; if (b.Down > 0) continue; float high = b.H; if (t.Opened.TryGetValue(i, out var h) && h.Whole > 0) high *= (float)h.Count / h.Whole; map.Box(b.X - b.W / 2, b.Z - b.D / 2, b.X + b.W / 2, b.Z + b.D / 2, high); } }
    Image Make() { Boxes(); return Finish(); }
    Image Finish() { map.Pack(); var i = Image.CreateFromData(N, N, false, Image.Format.Rgh, map.Halves); i.GenerateMipmaps(); return i; }
    public override void _Process(double delta)
    {
        if (!on) return; Stand((float)delta); if (work is { IsCompleted: true }) { if (work.IsCompletedSuccessfully) pic.Update(work.Result); work.Result?.Dispose(); work = null; }
        if ((wait -= (float)delta) > 0 || work != null) return; wait = 0.5f; bool there = w.Isles == null || w.Isles.HomeThere; if (!there) { on = false; RenderingServer.GlobalShaderParameterSet(Names.Of("look_walls_at"), Vector4.Zero); RenderingServer.GlobalShaderParameterSet(Names.Of("look_heights_at"), Vector4.Zero); return; }
        long n = Count(); if (n == was) return; was = n; Boxes(); work = Crew.Run(Finish);
    }
}
