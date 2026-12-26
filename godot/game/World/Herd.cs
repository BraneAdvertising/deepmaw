using System;
using Godot;

namespace Deepmaw;

/// <summary>Draws a great many small things of one kind (people, cars, crabs, benches) at a price that depends on what is seen of them: only what is in the picture, a finer or rougher mesh by its size on the screen, and a shadow only from
/// those near enough for one, thrown by a rough mesh of its own. (A MultiMesh as large as the map is drawn whole in the picture and again in each of the four shadow maps.) Every thing keeps its place in the buffer as long as it stays
/// in the same mesh: the engine takes the movement of a thing from the same place of the last picture, and FSR smears whatever changes places.
/// Once a picture: Begin, Put for each thing that is there, End.</summary>
public sealed class Herd
{
    /// <summary>For herds that follow the players: the far towns lie up to 33 km from the first island, and what leaves its box is not drawn. The cars and people there use the same.</summary>
    public static readonly Aabb Wide = new(new Vector3(-6e4f, -900, -6e4f), new Vector3(1.2e5f, 10000, 1.2e5f));
    sealed class Bin { public MultiMesh Mesh; public MultiMeshInstance3D Node; public float[] Buf; public int[] Who, At; public int Top, Count, Tris; public bool News; }
    Bin[] pic; readonly Bin shade; readonly int[] seen, shaded; readonly float[] until; readonly float size; readonly byte[] bin; int tick;
    Vector3 eye, dir; float openS, openC, focal, dark; /// <summary>Points on the screen of one metre at a distance of one metre, as the levels are chosen by.</summary>
    public float Focal => focal;
    /// <summary>For Put: a transform by rows, then (colours) COLOR, then INSTANCE_CUSTOM.</summary>
    public readonly float[] One; readonly int W;
    public int Drawn { get; private set; }
    public int Triangles { get { int n = 0; foreach (var b in pic) n += b.Count * b.Tris; return n; } }

    /// <summary>meshes: fine to rough, the last (or dark) also throws the shadow; until: size on the screen (points of a picture 1080 high) down to which each is used, below the last nothing is drawn; size: metres of a thing of scale 1; caps: room in each (a full mesh hands on to the next).</summary>
    public Herd(Node3D parent, string name, Aabb all, int things, float size, Mesh[] meshes, float[] until, int[] caps, int shadows, bool colours = false, Mesh dark = null)
    {
        W = colours ? 20 : 16; One = new float[W]; this.size = size; this.until = until; seen = new int[things]; shaded = new int[things]; bin = new byte[things]; pic = new Bin[until.Length]; for (int i = 0; i < until.Length; i++) pic[i] = Make(meshes[i], Math.Min(caps[i], things), $"{name}{i}", GeometryInstance3D.ShadowCastingSetting.Off); if (shadows > 0) shade = Make(dark ?? meshes[^1], Math.Min(shadows, things), name + "Shadow", GeometryInstance3D.ShadowCastingSetting.ShadowsOnly); if (until.Length == 0) pic = Array.Empty<Bin>();   // a herd of shadows alone
        Bin Make(Mesh m, int n, string id, GeometryInstance3D.ShadowCastingSetting how)
        {
            n = Math.Max(1, n); var b = new Bin { Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = colours, UseCustomData = true, Mesh = m, InstanceCount = n, CustomAabb = all /* or the engine goes through all of them at every upload to find the box: 0.23 ms for 5000, 0.08 with it */ }, Buf = new float[n * W], Who = new int[n], At = new int[things], Tris = ((ArrayMesh)m).SurfaceGetArrayIndexLen(0) / 3 }; Array.Fill(b.Who, -1); Array.Fill(b.At, -1); b.Mesh.VisibleInstanceCount = 0; parent.AddChild(b.Node = new MultiMeshInstance3D { Name = id, Multimesh = b.Mesh, CustomAabb = all, CastShadow = how }); return b;
        }
    }
    /// <summary>fine: 1 on High, less on lower levels; shadow: metres up to which the sun's shadows are drawn at all.</summary>
    public void Begin(Camera3D cam, float fine, float shadow)
    {
        tick++; eye = cam.GlobalPosition; dir = -cam.GlobalBasis.Z; float t = MathF.Tan(cam.Fov * MathF.PI / 360); focal = 540 / t * fine; float open = MathF.Atan(t * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.06f; openS = MathF.Sin(open); openC = MathF.Cos(open); dark = shadow; look.Look(cam, shadow);
    }
    /// <summary>What a thing's size on the screen must be for a shadow.</summary>
    /// <summary>How many times its size a thing may stand beyond the reach of the shadows and still throw one into it.</summary>
    public float Long = 1;
    public float ShadowFrom = 9, ShadowTo = float.MaxValue;
    /// <summary>How large the thing with these numbers is on the screen, in points of a picture 1080 high.</summary>
    public float Size(ReadOnlySpan<float> from, float scale) { float x = from[3] - eye.X, y = from[7] - eye.Y, z = from[11] - eye.Z; return size * scale * focal / (MathF.Sqrt(x * x + y * y + z * z) + 1e-3f); }
    /// <summary>Before anything is worked out for it: can a thing of this scale at this place be in the picture, large enough, or throw a shadow into it? room: metres it may reach beyond its size (an umbrella, a door).</summary>
    public bool May(float x, float y, float z, float scale, float room = 0)
    {
        x -= eye.X; y -= eye.Y; z -= eye.Z; float s = size * scale, d = MathF.Sqrt(x * x + y * y + z * z) + 1e-3f; if (s * focal / d < Least) return false; s += room; return d < 3 * s || look.Falls(x, y, z, s);
    }
    /// <summary>The same by size alone, with the height left out: true if it is certainly too small to be drawn.</summary>
    public bool Tiny(float x, float z, float scale) { x -= eye.X; z -= eye.Z; float s = size * scale * focal; return s * s < Least * Least * (x * x + z * z); }
    /// <summary>For the check of May and Tiny (--checkmay): has it been taken into this picture, or its shadow?</summary>
    public bool Has(int thing) => thing < seen.Length && (seen[thing] == tick || shaded[thing] == tick);
    public static readonly bool Check = Main.Arg("checkmay") != null; public static long Left, Lost;
    float Least => until.Length > 0 ? until[^1] : ShadowFrom;   // Put draws nothing below it, no shadow either
    /// <summary>True: it is in the picture. shade: another herd draws it, this one only its shadow.</summary>
    public bool Put(int thing, float scale, bool shadeOnly = false) => Put(thing, scale, One, 0, true, shadeOnly);
    /// <summary>The numbers of the thing stand in from, beginning at o. moves false: they are the same as in the last picture (trees), then nothing is sent to the card for it.</summary>
    public bool Put(int thing, float scale, float[] from, int o, bool moves, bool shadeOnly = false, bool picture = true)
    {
        if (thing >= seen.Length) return false; bool drawn = false; float x = from[o + 3] - eye.X, y = from[o + 7] - eye.Y, z = from[o + 11] - eye.Z, s = size * scale, dd = x * x + y * y + z * z, d = MathF.Sqrt(dd) + 1e-3f, px = s * focal / d; if (px < (until.Length > 0 ? until[^1] : ShadowFrom)) return false; int k = 0; while (k < until.Length && px < until[k]) k++;
        float ahead = x * dir.X + y * dir.Y + z * dir.Z; if (picture && pic.Length > 0 && !shadeOnly) if (d < 3 * s || MathF.Sqrt(MathF.Max(0, dd - ahead * ahead)) * openC - ahead * openS < s)
        {
            if (seen[thing] == tick - 1 && bin[thing] is byte b && b < k && px > until[b] * 0.87f) k = b;   // no flicker between two meshes at the limit
            while (k < pic.Length && !Take(pic[k], thing, from, o, moves)) k++; if (k < pic.Length) { seen[thing] = tick; bin[thing] = (byte)k; drawn = true; }
        }
        if (shade != null && px > ShadowFrom && px <= ShadowTo && d < dark * 1.1f + s * Long && look.Falls(x, y, z, s) && Take(shade, thing, from, o, moves)) shaded[thing] = tick; return drawn;
    }
    /// <summary>What a camera sees, and which shadows can fall into it.</summary>
    public sealed class Eye
    {
        Vector3 at, dir, rays; float openS, openC, steep, dark; static readonly bool all = Main.Arg("allshadows") != null;   // to compare
        /// <summary>shadow: metres to which the shadows are drawn.</summary>
        public void Look(Camera3D cam, float shadow) { at = cam.GlobalPosition; dir = -cam.GlobalBasis.Z; float t = MathF.Tan(cam.Fov * MathF.PI / 360), open = MathF.Atan(t * MathF.Sqrt(1 + 1.78f * 1.78f)) + 0.06f; openS = MathF.Sin(open); openC = MathF.Cos(open); dark = shadow; rays = all ? Vector3.Zero : Quality.Rays; steep = 1.5f / MathF.Max(0.12f, -rays.Y); }
        public bool Shadow(Vector3 p, float s) { p -= at; return p.Length() < dark * 1.1f + 2.5f * s && Falls(p.X, p.Y, p.Z, s); }
        /// <summary>Neither a thing of size s at this place nor its shadow is in the picture.</summary>
        public bool Out(Vector3 p, float s) { p -= at; return p.Length() > 3 * s && !Falls(p.X, p.Y, p.Z, s); }
        /// <summary>Can the thing of size s (seen from the camera) or the shadow it throws be in the picture? What stands behind the camera with the sun before it cannot, and every shadow is drawn in each ring of the shadow map.</summary>
        public bool Falls(float x, float y, float z, float s)
        {
            if (rays == Vector3.Zero) return true; const int Steps = 6; float step = steep * s / Steps, r = s + 0.5f * step;   // balls along the way of the shadow
            for (int i = 0; i <= Steps; i++, x += rays.X * step, y += rays.Y * step, z += rays.Z * step) { float dd = x * x + y * y + z * z, ahead = x * dir.X + y * dir.Y + z * dir.Z; if (dd < r * r || MathF.Sqrt(MathF.Max(0, dd - ahead * ahead)) * openC - ahead * openS < r) return true; }
            return false;
        }
    }
    readonly Eye look = new();
    bool Take(Bin b, int thing, float[] from, int o, bool moves)
    {
        int at = b.At[thing]; if (at >= 0 && !moves) return true; if (at < 0) { if (b.Count >= b.Who.Length) return false; at = Hole(b); b.Who[at] = thing; b.At[thing] = at; b.Count++; if (at >= b.Top) b.Top = at + 1; }
        from.AsSpan(o, W).CopyTo(b.Buf.AsSpan(at * W, W)); b.News = true; return true;
    }
    /// <summary>A thing that does not move has changed after all (a tree was felled): its numbers are read again.</summary>
    public void Changed(int thing) { foreach (var b in pic) Drop(b, thing); if (shade != null) Drop(shade, thing); }
    void Drop(Bin b, int thing) { if (thing >= b.At.Length) return; int at = b.At[thing]; if (at < 0) return; b.Who[at] = -1; b.At[thing] = -1; b.Count--; Array.Clear(b.Buf, at * W, W); b.News = true; }
    int next; int Hole(Bin b) { if (b.Count == b.Top) return b.Top; if (next >= b.Top) next = 0; for (int i = 0; i < b.Top; i++) { int j = next + i; if (j >= b.Top) j -= b.Top; if (b.Who[j] < 0) { next = j + 1; return j; } } return b.Top; }
    public void End() { Drawn = 0; for (int i = 0; i < pic.Length; i++) { Close(pic[i], seen, i); Drawn += pic[i].Count; } if (shade != null) Close(shade, shaded, -1); }
    void Close(Bin b, int[] stamp, int k)
    {
        for (int i = 0; i < b.Top; i++) { int w = b.Who[i]; if (w >= 0 && (stamp[w] != tick || (k >= 0 && bin[w] != k))) Drop(b, w); }
        for (int moves = 0; moves < 12 && b.Top - b.Count > 8 + b.Count / 4; moves++) { while (b.Top > 0 && b.Who[b.Top - 1] < 0) b.Top--; if (b.Top == b.Count || b.Top == 0) break; int from = b.Top - 1, to = Hole(b); if (to >= from) break; Array.Copy(b.Buf, from * W, b.Buf, to * W, W); Array.Clear(b.Buf, from * W, W); int w = b.Who[from]; b.Who[to] = w; b.At[w] = to; b.Who[from] = -1; b.Top--; b.News = true; }
        while (b.Top > 0 && b.Who[b.Top - 1] < 0) b.Top--; if (b.Top > 0 && b.News) RenderingServer.MultimeshSetBuffer(b.Mesh.GetRid(), b.Buf); if (b.Mesh.VisibleInstanceCount != b.Top) b.Mesh.VisibleInstanceCount = b.Top; b.Node.Visible = b.Top > 0 || EmptyGuard.Loading; b.News = false;
    }
    public override string ToString() => $"{string.Join(" + ", Array.ConvertAll(pic, b => $"{b.Count}x{b.Tris}"))}{(shade == null ? "" : $", shadows {shade.Count}x{shade.Tris}")}";
}
