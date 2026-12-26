using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;
using Making;
using Mesh = Godot.Mesh;

namespace Deepmaw;

/// <summary>
/// States that any thing can have, drawn from what it is made of and never made for one thing: burning, frozen, wet, charged, hot, smoking; ground that is sticky or slippery; and how a thing flies apart.
/// Set(node, state, strength, where) and nothing more: a second coat goes over whatever the node wears (shaders/fx/states.gdshader), and flames, drops, mist and sparks come out of its surface. How a state goes over the thing is core/Make/Spread.cs, which rules may read as well.
/// Without a Thing (a monster, a model) all of it counts as one part, and Spots says where its surface is. The rules (what catches fire when, who is hurt) are not here.
/// </summary>
public partial class Fx
{
    /// <summary>So many things can be in a state at once; one more takes the place of the farthest.</summary>
    public const int MostStates = 24; const int PartsMost = 128, States = 6;
    /// <summary>A place on the surface, in the numbers of the thing.</summary>
    internal struct Spot { public Vector3 At, Out; public int Part; public float Fire, Lasts, Flame, Smoke, Current; /* it blackens in the heat and does not glow */ public bool Chars; }
    /// <summary>One thing with something the matter.</summary>
    public sealed class Ailing
    {
        internal Node3D Node; internal Func<Transform3D> Place; internal Func<int, Vector3> Live; internal Making.Thing Thing; internal readonly List<GeometryInstance3D> Skins = new(); internal ShaderMaterial Coat; internal Spot[] Spots = Array.Empty<Spot>(); internal Lazy<Spot[]> Finds; internal readonly bool[] Waits = new bool[States]; internal bool Gone, Moves; /* in pieces: its coat is one that goes with them */ internal Vector3 Heart; /* of its fire, own numbers */ internal float Blaze, Share = 1; /* of the thing that is left in this node */ internal Decal Shine; internal Vector3 Low, High; internal float Size;
        internal readonly float[] Much = new float[States], Aim = new float[States], Age = new float[States]; internal readonly Spread[] Way = new Spread[States]; internal float Flames, Smokes, Drops, Bolts, Mist; internal readonly List<(int Spot, float When, float Long)> Ice = new();
        /// <summary>0 to 1: how much of a state it has now.</summary>
        public float Of(State s) => Much[(int)s];
        /// <summary>Seconds since it began.</summary>
        public float Since(State s) => Age[(int)s];
        /// <summary>The way of a state over the parts, for rules that ask the same; null without a Thing, and for the few pictures in which it is worked out.</summary>
        public Spread Over(State s) => Way[(int)s];
    }
    readonly List<Ailing> ailing = new(); readonly Stack<ShaderMaterial> coats = new(), movers = new(); const int MostMovers = 6; MultiMeshInstance3D icicles; const int Icicles = 192; readonly float[] iceBuf = new float[Icicles * 12]; int stateWarm;
    readonly (Decal D, float Age, float Life, float Much)[] patches = new (Decal, float, float, float)[10]; int nextPatch; /// <summary>Things will be made by word here: their surfaces are rehearsed while the game loads as well. Set it before the first picture.</summary>
    public bool ByWord; Texture2D goo, gooOrm, gooNrm, film, filmOrm, filmNrm;
    /// <summary>For pictures and tests: things in a state now.</summary>
    public int StatesNow => ailing.Count;

    void MakeStates()
    {
        var sh = GD.Load<Shader>("res://shaders/fx/states.gdshader"); for (int i = 0; i < MostStates; i++) coats.Push(new ShaderMaterial { Shader = sh, RenderPriority = 1 }); { var moved = new Shader { Code = Moved.Twin(sh).Code.Replace("part = min(int(CUSTOM2.r", "part = min(int(CUSTOM2.g") }; for (int i = 0; i < MostMovers; i++) movers.Push(new ShaderMaterial { Shader = moved, RenderPriority = 1 }); }
        var cone = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0, Height = 1, RadialSegments = 6, Rings = 1, CapBottom = false }; var arr = cone.GetMeshArrays(); var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex]; for (int i = 0; i < v.Length; i++) v[i].Y -= 0.5f; arr[(int)Mesh.ArrayType.Vertex] = v; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr); m.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/ice.gdshader") });
        AddChild(icicles = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = Icicles, VisibleInstanceCount = 1 }, CustomAabb = Herd.Wide, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        MakeShine(); MakeParts(); MakePatches(); for (int i = 0; i < patches.Length; i++) { bool s = i % 2 == 0; var d = new Decal { CullMask = ~Bodies & 0xfffff, TextureAlbedo = s ? goo : film, TextureOrm = s ? gooOrm : filmOrm, TextureNormal = s ? gooNrm : filmNrm, Visible = false, UpperFade = 0.4f, LowerFade = 0.4f, NormalFade = 0.4f }; AddChild(d); patches[i].D = d; }
    }
    /// <summary>Two pools with a ragged rim: thick goo with bubbles and strings, and a film as thin as oil. Colour, gloss and relief.</summary>
    void MakePatches()
    {
        const int S = 192; var f = new FastNoiseLite { Seed = 11, Frequency = 0.022f, FractalOctaves = 4 }; float H(int x, int y, bool sticky)
        {
            float u = (x - S / 2f) / (S / 2f), w = (y - S / 2f) / (S / 2f), r = MathF.Sqrt(u * u + w * w), n = f.GetNoise2D(x + (sticky ? 0 : 500), y), rim = Num.Clamp01((0.78f - r + 0.5f * n) * (sticky ? 5 : 9)) * Num.Clamp01((1 - r) * 8); if (!sticky) return rim;
            float blob = MathF.Max(0, f.GetNoise2D(2.7f * x + 90, 2.7f * y)) * 1.1f, string_ = MathF.Max(0, 1 - 11 * MathF.Abs(f.GetNoise2D(1.5f * x + 300, 1.5f * y))) * 0.3f; return rim * (0.6f + blob + string_);
        }
        foreach (bool s in new[] { true, false })
        {
            var a = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var o = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var n = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float h = H(x, y, s), dx = H(Math.Min(S - 1, x + 1), y, s) - H(Math.Max(0, x - 1), y, s), dy = H(x, Math.Min(S - 1, y + 1), s) - H(x, Math.Max(0, y - 1), s); float cover = Num.Clamp01(h * (s ? 2.2f : 1)); a.SetPixel(x, y, s ? new Color(0.34f + 0.22f * h, 0.24f + 0.16f * h, 0.05f + 0.03f * h, 0.94f * cover) : new Color(0.05f, 0.058f, 0.065f, 0.55f * cover)); o.SetPixel(x, y, new Color(1, s ? 0.12f : 0.02f, 0, cover)); var q = new Vector3(-dx * (s ? 5 : 1.2f), -dy * (s ? 5 : 1.2f), 1).Normalized(); n.SetPixel(x, y, new Color(0.5f + 0.5f * q.X, 0.5f - 0.5f * q.Y, 0.5f + 0.5f * q.Z, cover)); }
            a.GenerateMipmaps(); o.GenerateMipmaps(); n.GenerateMipmaps(); var (ta, to, tn) = (ImageTexture.CreateFromImage(a), ImageTexture.CreateFromImage(o), ImageTexture.CreateFromImage(n)); if (s) (goo, gooOrm, gooNrm) = (ta, to, tn); else (film, filmOrm, filmNrm) = (ta, to, tn);
        }
    }

    // ---- what the game asks for -------------------------------------------------------------------------------------
    /// <summary>
    /// A state for a thing, 0 to 1; 0 ends it (it fades within a second, what is burnt stays black until Clear). at: where it begins, in the world; without it the foot of the thing. thing: its recipe, if it has one.
    /// since: it has had it for so many seconds (a piece that broke off a burning thing); only: these parts of the thing are left in this node.
    /// place: where it stands, if that is not the node's own transform (a MultiMesh). live: places on the surface of something that moves its shape, by number, in the world.
    /// </summary>
    public Ailing Set(Node3D node, State state, float strength, Vector3? at = null, Making.Thing thing = null, Func<Transform3D> place = null, Func<int, Vector3> live = null, float since = 0, ICollection<int> only = null)
    {
        Ailing b = null; foreach (var q in ailing) if (q.Node == node) b = q; if (b == null) { if (strength <= 0) return null; b = Take(node, thing, place, live); if (only != null) { var set = new HashSet<int>(only); b.Finds = new(() => Array.FindAll(Surface(thing), s => set.Contains(s.Part))); } }
        int k = (int)state; strength = Num.Clamp01(strength); bool begins = b.Aim[k] <= 0 && b.Much[k] <= 0.01f && strength > 0; b.Aim[k] = strength; if (!begins) return b;
        b.Age[k] = 0; b.Waits[k] = true; var own = at is { } w ? b.Place().AffineInverse() * w : new Vector3((b.Low.X + b.High.X) / 2, b.Low.Y, (b.Low.Z + b.High.Z) / 2); Begin(b, state, own, at != null, since); if (state == State.Wet) Patch(b.Place() * new Vector3(own.X, b.Low.Y, own.Z), 0.42f * b.Size * b.Place().Basis.Scale.X, false, 0.7f * strength, 25); return b;
    }
    /// <summary>Nothing is the matter with it any more, at once.</summary>
    public void Clear(Node3D node) { for (int i = ailing.Count - 1; i >= 0; i--) if (ailing[i].Node == node) Drop(i); }
    /// <summary>Ground that holds fast or lets slide.</summary>
    public void Patch(Vector3 at, float radius, bool sticky, float strength = 1, float seconds = 30)
    {
        int i = nextPatch % (patches.Length / 2) * 2 + (sticky ? 0 : 1); nextPatch++; ref var p = ref patches[i]; float a = U() * 6.28f; p.D.Size = new Vector3(2 * radius, MathF.Max(0.6f, 0.4f * radius), 2 * radius); p.D.Transform = new Transform3D(new Basis(Vector3.Up, a), at); p.D.Visible = true; p.Age = 0; p.Life = seconds; p.Much = Num.Clamp01(strength); p.D.AlbedoMix = 0;
    }
    /// <summary>No patches any more.</summary>
    public void Dry() { for (int i = 0; i < patches.Length; i++) patches[i].D.Visible = false; }
    /// <summary>A current that leaps from one place to another.</summary>
    public void Leap(Vector3 from, Vector3 to, float strength = 1, Color? colour = null)
    {
        var way = to - from; float l = way.Length(); if (l < 0.01f) return; var side = way.Cross(Vector3.Up); side = side.LengthSquared() < 1e-6f ? Vector3.Right : side.Normalized(); var up = side.Cross(way / l); float w = 0.006f * MathF.Sqrt(MathF.Max(0.25f, l)) * (0.6f + strength), hold = Calm < 1 ? 0.25f : 0.07f;
        /* halved again and again, each time with half the shift: large bends and small ones, as lightning has them */ int n = l > 1.2f ? 16 : 8; Span<Vector3> p = stackalloc Vector3[n + 1]; p[0] = from; p[n] = to; float off = 0.15f * l; for (int step = n; step > 1; step /= 2, off *= 0.55f) for (int k = step / 2; k < n; k += step) p[k] = (p[k - step / 2] + p[k + step / 2]) / 2 + (side * N() + up * N()) * off;
        for (int k = 1; k <= n; k++) { Bolt(p[k - 1], p[k], w, hold, colour); if (k < n - 2 && U() < 0.13f) { var q = p[k] + (way / l * R(0.05f, 0.14f) + side * N() * 0.12f + up * N() * 0.12f) * l; Bolt(p[k], q, 0.5f * w, hold, colour); Bolt(q, q + (way / l * 0.06f + side * N() * 0.07f + up * N() * 0.07f) * l, 0.3f * w, hold, colour); } }
        for (int i = Many(3); i > 0; i--) Sparks.Add(to, new Vector3(N(), U(), N()) * 2.2f * MathF.Sqrt(l), R(0.15f, 0.5f), 0.4f * w, colour ?? new Color(0.6f, 0.85f, 1), 6 * Calm, 9.8f, 0.5f, Ground(to.X, to.Z) + 0.02f, 0.03f);
    }
    void Bolt(Vector3 a, Vector3 b, float w, float hold, Color? colour = null) { var c0 = colour is { } k ? k.Lerp(Colors.White, 0.55f) : new Color(0.62f, 0.84f, 1); var c1 = colour is { } k1 ? k1 * k1 : new Color(0.16f, 0.36f, 1); const float slow = 0.001f; /* a streak is as long as its way in Long seconds: here it hardly moves and is only long */ Sparks.Add((a + b) / 2, (b - a) * slow, hold, w, c0, 16 * MathF.Max(Calm, 0.25f), 0, 0, -1e9f, 1 / slow); Sparks.Add((a + b) / 2, (b - a) * slow, hold, 4.5f * w, c1, 1.6f * MathF.Max(Calm, 0.25f), 0, 0, -1e9f, 1 / slow); }
    // ---- inside -----------------------------------------------------------------------------------------------------
    static void Skins(Node n, List<GeometryInstance3D> into) { if (n is MeshInstance3D or MultiMeshInstance3D) into.Add((GeometryInstance3D)n); foreach (var c in n.GetChildren()) Skins(c, into); }
    Ailing Take(Node3D node, Making.Thing thing, Func<Transform3D> place, Func<int, Vector3> live)
    {
        if (coats.Count == 0) { int far = 0; float most = -1; for (int i = 0; i < ailing.Count; i++) { float d = GodotObject.IsInstanceValid(ailing[i].Node) ? ailing[i].Place().Origin.DistanceSquaredTo(lens) : 1e30f; if (d > most) { most = d; far = i; } } Drop(far); }
        var b = new Ailing { Node = node, Thing = thing, Place = place ?? (() => node.GlobalTransform), Live = live, Coat = coats.Pop() }; Skins(node, b.Skins); if (thing != null) { b.Low = Of(thing.Low); b.High = Of(thing.High); } else { var box = new Aabb(); bool any = false; foreach (var g in b.Skins) { var q = node.GlobalTransform.AffineInverse() * g.GlobalTransform * g.GetAabb(); box = any ? box.Merge(q) : q; any = true; } b.Low = box.Position; b.High = box.End; }
        b.Size = MathF.Max(0.05f, (b.High - b.Low).Length()); b.Finds = new(() => thing != null ? Surface(thing) : Round(b)); foreach (var g in b.Skins) g.MaterialOverlay = b.Coat; var c = b.Coat; c.SetShaderParameter(Names.Of("box_low"), new Vector4(b.Low.X, b.Low.Y, b.Low.Z, 1 / b.Size)); c.SetShaderParameter(Names.Of("box_high"), new Vector4(b.High.X, b.High.Y, b.High.Z, Calm < 1 ? 0 : 1)); c.SetShaderParameter(Names.Of("much"), Vector4.Zero); c.SetShaderParameter(Names.Of("heat"), Vector4.Zero); ailing.Add(b); return b;
    }
    void Drop(int i) { var b = ailing[i]; ailing.RemoveAt(i); b.Gone = true; Dark_(b); foreach (var g in b.Skins) if (GodotObject.IsInstanceValid(g) && g.MaterialOverlay == b.Coat) g.MaterialOverlay = null; (b.Moves ? movers : coats).Push(b.Coat); }
    static readonly string[] Worn = { "fire_in", "fire_how", "other_in", "other_how", "red", "heat_at", "ice_at", "box_low", "box_high", "blaze", "much", "since", "heat" };
    /// <summary>What was the matter with a thing goes over to its pieces: the fire burns on where it was, what is black stays black. go: where a place of a piece is now, in the world.</summary>
    void Inherit(Ailing a, MeshInstance3D node, Moved.One parts, Broken how, Func<int, Vector3, Vector3> go)
    {
        if (movers.Count == 0 || a.Spots.Length == 0) return; var b = new Ailing { Node = node, Thing = a.Thing, Place = () => node.GlobalTransform, Coat = movers.Pop(), Moves = true, Low = a.Low, High = a.High, Size = a.Size, Finds = a.Finds, Heart = a.Heart, Blaze = a.Blaze }; var of = new List<int>(); var spots = new List<Spot>();
        foreach (var s in a.Spots) { int best = -1; float near = 1e9f; for (int k = 0; k < how.Pieces.Count && k < Moved.Most; k++) { var p = how.Pieces[k]; if (Array.IndexOf(p.Parts, s.Part) < 0) continue; var d = (s.At - Of(p.Middle)).Abs() - Of(p.Half); float out_ = d.Max(Vector3.Zero).LengthSquared(); if (out_ < near) { near = out_; best = k; } } if (best < 0) continue; of.Add(best); spots.Add(s); }
        b.Spots = spots.ToArray(); b.Live = i => go(of[i], b.Spots[i].At); for (int k = 0; k < States; k++) { b.Much[k] = a.Much[k]; b.Aim[k] = a.Waits[k] ? 0 : a.Aim[k]; b.Age[k] = a.Age[k]; b.Way[k] = a.Way[k]; } foreach (string n in Worn) if (a.Coat.GetShaderParameter(n) is { VariantType: not Variant.Type.Nil } v) b.Coat.SetShaderParameter(n, v); parts.Coat = b.Coat; node.MaterialOverlay = b.Coat; b.Skins.Add(node); ailing.Add(b);
    }
    static Vector3 Of(V v) => new(v.X, v.Y, v.Z); static V To(Vector3 v) => new(v.X, v.Y, v.Z);
    /// <summary>Places on the surface, more where there is more of it, the same for the same thing.</summary>
    static Spot[] Surface(Making.Thing t)
    {
        var m = t.Draw(1); int n = m.Triangles; var sum = new float[n + 1]; for (int i = 0; i < n; i++) { V a = m.At[m.Index[3 * i]], b = m.At[m.Index[3 * i + 1]], c = m.At[m.Index[3 * i + 2]]; sum[i + 1] = sum[i] + V.Cross(b - a, c - a).Length; } var dice = new Dice(t.Seed + 77); int count = Math.Clamp(60 + 2 * t.Parts.Count, 60, 160); var s = new Spot[count];
        for (int k = 0; k < count; k++) { float want = (k + dice.Next()) / count * sum[n]; int i = Array.BinarySearch(sum, want); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, n - 1); int x = m.Index[3 * i], y = m.Index[3 * i + 1], z = m.Index[3 * i + 2]; float u = dice.Next(), w = dice.Next(); if (u + w > 1) { u = 1 - u; w = 1 - w; } s[k] = new Spot { At = Of(m.At[x] + (m.At[y] - m.At[x]) * u + (m.At[z] - m.At[x]) * w), Out = Of(m.Normal[x]), Part = m.Part[x] }; }
        return s;
    }
    /// <summary>Without a recipe: a grain of places on an egg inside its box; Live gives better ones.</summary>
    static Spot[] Round(Ailing b) { var s = new Spot[80]; var mid = (b.Low + b.High) / 2; var half = (b.High - b.Low) / 2; for (int i = 0; i < s.Length; i++) { float y = 1 - 2 * (i + 0.5f) / s.Length, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; var o = new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); s[i] = new Spot { At = mid + o * half * 0.8f, Out = o }; } return s; }
    /// <summary>What is worked out beside the picture when a state begins.</summary>
    sealed class Plan { public Ailing B; public State State; public Vector3 At; public float Since; public Spread Way; public Vector4[] Come, How; public float[] One; public (float Fire, float Lasts, float Flame, float Smoke)[] Spots; public List<(int, float, float)> Ice; }
    readonly System.Collections.Concurrent.ConcurrentQueue<Plan> plans = new();
    /// <summary>1: it glows red, 0: it blackens and smokes, or is only warm.</summary>
    static float Reds(Stuff s) => s.Name == "water" || s.Burns ? 0 : s.Metal > 0 || s.Conducts ? 1 : s.Hard >= 0.5f && !s.Food && s.Name != "ice" ? 0.75f : 0;
    void Begin(Ailing b, State state, Vector3 at, bool told, float since) { uint seed = rnd.Randi(); Task.Run(() => { var q = Work(b, state, at, told, seed); q.Since = since; plans.Enqueue(q); }); }
    static Plan Work(Ailing b, State state, Vector3 at, bool told, uint seed)
    {
        var spots = b.Finds.Value; var q = new Plan { B = b, State = state, At = at }; Spread w = b.Thing == null ? null : q.Way = new Spread(b.Thing, state, To(at), told); float pace = 2.2f / b.Size;   // one part: over it in some seconds, however large
        if (state is State.Burning or State.Charged)
        {
            q.Come = new Vector4[PartsMost]; q.How = new Vector4[PartsMost]; q.One = new float[PartsMost]; for (int i = 0; i < PartsMost; i++)
            {
                if (w == null) { q.Come[i] = new Vector4(at.X, at.Y, at.Z, 0); q.How[i] = new Vector4(3.2f * pace, 26, 0.1f, 0.6f); q.One[i] = 0.3f * pace; continue; } if (i >= w.At.Length) break; var e = w.Enters[i]; var burn = Making.Burn.Of(b.Thing.Parts[i].Stuff); q.Come[i] = new Vector4(e.X, e.Y, e.Z, w.At[i]); q.How[i] = new Vector4(MathF.Min(w.Pace[i], 1e3f), w.Lasts[i], burn.Ash, burn.Glow); q.One[i] = MathF.Min(w.Pace[i], 1e3f);
            }
            q.Spots = new (float, float, float, float)[spots.Length]; for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i]; if (state == State.Charged) q.Spots[i].Fire = w == null ? 0.3f * pace * s.At.DistanceTo(at) : w.When(s.Part, To(s.At)); else if (w == null) q.Spots[i] = (s.At.DistanceTo(at) * 3.2f * pace, 26, 0.8f, 0.5f); else { var burn = Making.Burn.Of(b.Thing.Parts[s.Part].Stuff); q.Spots[i] = (w.When(s.Part, To(s.At)), w.Lasts[s.Part], burn.Flame, burn.Smoke); }
            }
        }
        else if (state == State.Frozen) { var dice = new Dice(seed); q.Ice = new(); int want = Math.Clamp((int)(6 + 5 * MathF.Sqrt(b.Size)), 6, 20); for (int n = 0; n < spots.Length; n++) if (spots[n] is var s && s.Out.Y < 0.35f && q.Ice.Count < want && s.At.Y > b.Low.Y + 0.12f * (b.High.Y - b.Low.Y)) q.Ice.Add((n, 2.6f * s.At.DistanceTo(at) / b.Size + 1 + dice.Next(), dice.Range(0.035f, 0.12f) * MathF.Pow(b.Size, 0.75f))); }
        else if (state == State.Hot) { q.One = new float[PartsMost]; for (int i = 0; i < PartsMost; i++) q.One[i] = b.Thing == null ? 0.6f : i < b.Thing.Parts.Count ? Reds(b.Thing.Parts[i].Stuff) : 0; }
        return q;
    }
    /// <summary>One at most in every picture: many that begin at once are spread over as many pictures.</summary>
    Plan half; void HandOver()
    {
        for (var q = half; q != null || plans.TryDequeue(out q); q = null)
        {
            var b = q.B; bool second = q == half; half = null; if (b.Gone) continue; if (!second && q.Come != null) { b.Coat.SetShaderParameter(Names.Of(q.State == State.Burning ? "fire_in" : "other_in"), q.Come); half = q; return; }   // the long lists one after the other
            int k = (int)q.State; b.Waits[k] = false; b.Age[k] = q.Since; b.Way[k] = q.Way; var c = b.Coat; if (b.Spots.Length == 0) { b.Spots = b.Finds.Value; if (b.Thing != null) b.Share = Math.Clamp(b.Spots.Length / (float)Math.Clamp(60 + 2 * b.Thing.Parts.Count, 60, 160), 0.08f, 1); } switch (q.State)
            {
                case State.Burning: c.SetShaderParameter(Names.Of("fire_how"), q.How); for (int i = 0; i < b.Spots.Length; i++) (b.Spots[i].Fire, b.Spots[i].Lasts, b.Spots[i].Flame, b.Spots[i].Smoke) = q.Spots[i]; break;
                case State.Charged: c.SetShaderParameter(Names.Of("other_how"), q.One); for (int i = 0; i < b.Spots.Length; i++) b.Spots[i].Current = q.Spots[i].Fire; break;
                case State.Frozen: c.SetShaderParameter(Names.Of("ice_at"), q.At); b.Ice.Clear(); b.Ice.AddRange(q.Ice); break; case State.Hot: c.SetShaderParameter(Names.Of("heat_at"), q.At); c.SetShaderParameter(Names.Of("red"), q.One); for (int i = 0; i < b.Spots.Length; i++) b.Spots[i].Chars = q.One[Math.Min(PartsMost - 1, b.Spots[i].Part)] < 0.1f; break;
            }
            return;
        }
    }
    int afire; MeshInstance3D trial; ShaderMaterial trialCoat;
    /// <summary>While the game loads: one thing as small as a grain gets every state, and every monster there the coat, so that neither program nor code is made when the first thing burns.</summary>
    void Rehearse()
    {
        stateWarm++; if (stateWarm == 1)
        {
            Street.Fill(); var t = Recipes.Make("cone", 1); AddChild(trial = new MeshInstance3D { Mesh = Shown.Build(Shown.Work(t, 0)[1], Shown.Skin), Scale = Vector3.One * 0.001f, Position = lens + gaze * 3 }); foreach (var s in Enum.GetValues<State>()) Set(trial, s, 1, null, t); Leap(trial.Position, trial.Position + new Vector3(0.012f, 0, 0), 0); Splinters(t, trial.GlobalTransform, trial.Position, 0); foreach (bool made in new[] { true, false }) { var n = new MeshInstance3D { Mesh = trial.Mesh, Scale = trial.Scale, Position = trial.Position }; trial.AddChild(n); n.TopLevel = true; n.GlobalTransform = trial.GlobalTransform; if (made) Build(n, t, 0.2f); else Break(n, t, n.GlobalPosition, 0.1f); }
            { var n = new MeshInstance3D { Mesh = trial.Mesh, MaterialOverlay = movers.Peek() }; trial.AddChild(n); }
            if (ByWord) { var jar = Words.Understand("jar").Make(1); trial.AddChild(new MeshInstance3D { Mesh = MakeView.Of(jar, 0), Scale = Vector3.One * 0.1f, MaterialOverlay = coats.Peek() }); var n = new MeshInstance3D { Mesh = MakeView.Of(jar, 0) }; trial.AddChild(n); n.TopLevel = true; n.GlobalTransform = trial.GlobalTransform; Build(n, jar, 0.2f); }
            trialCoat = coats.Pop(); foreach (var v in KaijuView.Live) Coat(v);
        }
        else if (stateWarm == 5) { Clear(trial); trial.QueueFree(); trial = null; foreach (var v in KaijuView.Live) Bare(v); coats.Push(trialCoat); }
        else trial.Position = lens + gaze * 3;
        void Coat(Node n) { if (n is GeometryInstance3D g && g.MaterialOverlay == null) g.MaterialOverlay = trialCoat; foreach (var c in n.GetChildren()) Coat(c); }
        void Bare(Node n) { if (n is GeometryInstance3D g && g.MaterialOverlay == trialCoat) g.MaterialOverlay = null; foreach (var c in n.GetChildren()) Bare(c); }
    }
    static float Burning(in Spot s, float t) => s.Lasts <= 0 || t <= s.Fire ? 0 : MathF.Min(1, (t - s.Fire) / 0.7f) * Num.Clamp01((s.Fire + s.Lasts - t) / (0.35f * s.Lasts));

    void Dwell(float dt)
    {
        int ice = 0; HandOver(); if (stateWarm < 5) { Rehearse(); if (stateWarm == 1) { iceBuf[0] = iceBuf[5] = iceBuf[10] = 1e-4f; var p = lens + gaze * 3; iceBuf[3] = p.X; iceBuf[7] = p.Y; iceBuf[11] = p.Z; Patch(p, 0.01f, true, 1, 0.1f); Patch(p, 0.01f, false, 1, 0.1f); RenderingServer.MultimeshSetBuffer(icicles.Multimesh.GetRid(), iceBuf); } if (stateWarm == 5) { Sweep(); Sparks.Empty(); Chunks.Empty(); } if (stateWarm == 5) icicles.Multimesh.VisibleInstanceCount = 0; }
        for (int i = 0; i < patches.Length; i++) { ref var q = ref patches[i]; if (!q.D.Visible) continue; q.Age += dt; if (q.Age > q.Life) { q.D.Visible = false; continue; } q.D.AlbedoMix = q.Much * MathF.Min(1, q.Age / 0.6f) * Num.Clamp01((q.Life - q.Age) / 3); q.D.Modulate = new Color(1, 1, 1, q.D.AlbedoMix); }
        int fires = 0; for (int i = ailing.Count - 1; i >= 0; i--)
        {
            var b = ailing[i]; if (b.Aim[0] > 0) fires++; if (!GodotObject.IsInstanceValid(b.Node) || !b.Node.IsInsideTree()) { Drop(i); continue; } var place = b.Place(); float scale = place.Basis.Scale.X, size = b.Size * scale, much = 0; for (int k = 0; k < States; k++) { if (b.Waits[k]) { much += 1; continue; } b.Much[k] = Num.Damp(b.Much[k], b.Aim[k], b.Aim[k] > b.Much[k] ? 6 : 2.5f, dt); if (b.Much[k] < 0.01f && b.Aim[k] <= 0 && k != (int)State.Burning) b.Much[k] = 0; if (b.Much[k] > 0) b.Age[k] += dt; much += b.Much[k]; }
            bool charred = b.Age[0] > 1 && b.Aim[0] <= 0; if (much < 0.02f && !charred) { Drop(i); continue; } var c = b.Coat; float A(State s) => b.Age[(int)s]; float M(State s) => b.Much[(int)s];
            c.SetShaderParameter(Names.Of("much"), new Vector4(charred ? 1 : M(State.Burning), M(State.Frozen), M(State.Wet), M(State.Charged))); c.SetShaderParameter(Names.Of("since"), new Vector4(A(State.Burning), A(State.Frozen), A(State.Wet), A(State.Charged))); c.SetShaderParameter(Names.Of("heat"), new Vector4(M(State.Hot), A(State.Hot), 1.8f / b.Size, 0));
            var to = place.Origin - lens; float far = to.Length(), see = (to.Dot(gaze) < 0.25f * far && far > 2 * size ? 0.25f : Math.Clamp(70 * size / MathF.Max(1, far), 0.15f, 1)) * Thin; if (b.Spots.Length > 0) { Give(b, place, scale, size, see, dt); Warm(b, i, place, scale, size, dt); }
            if (M(State.Frozen) > 0) foreach (var q in b.Ice) { if (ice >= Icicles) break; float grown = Num.Smooth(0, 4, A(State.Frozen) - q.When) * M(State.Frozen) * q.Long * scale; if (grown < 0.002f) continue; var at = b.Live != null ? b.Live(q.Spot) : place * b.Spots[q.Spot].At; int o = 12 * ice++; float w = 0.24f * grown; iceBuf[o] = w; iceBuf[o + 1] = iceBuf[o + 2] = 0; iceBuf[o + 3] = at.X; iceBuf[o + 4] = 0; iceBuf[o + 5] = grown; iceBuf[o + 6] = 0; iceBuf[o + 7] = at.Y; iceBuf[o + 8] = iceBuf[o + 9] = 0; iceBuf[o + 10] = w; iceBuf[o + 11] = at.Z; }
        }
        if (ice > 0) RenderingServer.MultimeshSetBuffer(icicles.Multimesh.GetRid(), iceBuf); icicles.Multimesh.VisibleInstanceCount = stateWarm < 5 ? Math.Max(1, ice) : ice; afire = fires;
    }
    /// <summary>What comes out of the surface in this picture.</summary>
    void Give(Ailing b, Transform3D place, float scale, float size, float see, float dt)
    {
        Vector3 At(int i) => b.Live != null ? b.Live(i) : place * b.Spots[i].At; int Any() => Math.Min(b.Spots.Length - 1, (int)(U() * b.Spots.Length)); float A(State s) => b.Age[(int)s]; float M(State s) => b.Much[(int)s]; float unit = MathF.Pow(size, 0.72f), slow = Math.Clamp(MathF.Sqrt(unit), 0.35f, 3);
        if (b.Aim[0] > 0)
        {
            float t = A(State.Burning); for (b.Flames += dt * see * Math.Clamp(8f / Math.Max(1, afire), 0.3f, 1) /* many fires share what one picture may hold */ * Math.Clamp(34 + 9 * size, 34, 70) * b.Share * (0.4f + 0.6f * M(State.Burning)); b.Flames >= 1; b.Flames--)
            {
                int i = Any(); for (int k = 0; k < 4 && Burning(b.Spots[i], t) < 0.2f; k++) i = Any(); /* a small fire still burns well */ ref var s = ref b.Spots[i]; float f = Burning(s, t) * s.Flame; if (f < 0.12f) continue; var p = At(i); float h = 0.17f * unit * R(0.7f, 1.35f) * f * (0.6f + 0.4f * M(State.Burning)); Puffs.Add(new Puff { X = p.X, Y = p.Y + 0.75f * h, Z = p.Z, Vy = 0.35f * h, Life = R(0.7f, 1.3f) * MathF.Max(0.6f, slow), S0 = 0.42f * h, S1 = 0.58f * h, Tall = 2, Turn = N() * 0.14f, A = 0.1f, R = 0.05f, G = 0.045f, B = 0.04f, Heat = 0.75f, Pic = U() < 0.6f ? Pic.Flame : Pic.Lick, FadeIn = 0.16f, FadeOut = 0.45f, Start = U() * 64, Rate = 30 / MathF.Max(0.6f, slow), Soft = 0.3f * h });
                if (U() < 0.16f) Sparks.Add(p + Vector3.Up * h, new Vector3(0.4f + 0.6f * N(), R(1, 2.6f), 0.6f * N()) * slow, R(0.6f, 1.8f), 0.006f * MathF.Sqrt(unit) + 0.002f, Ember, 5, -0.8f, 0.8f, -1e9f, 0.03f);
                if (U() < 0.30f * s.Smoke + 0.03f) Smoke(p + Vector3.Up * 2 * h, new Vector3(0.3f * N(), R(0.9f, 1.5f) * slow, 0.3f * N()), 0.09f * unit, R(0.26f, 0.44f) * unit, R(1.8f, 3.4f) * slow, Dark * R(0.8f, 2.2f - s.Smoke), 0.3f + 0.4f * s.Smoke, 0.3f * slow, 1.2f, unit < 1.6f || U() < 0.7f ? Pic.Wisp : Pic.Billow, 0, 0.6f);
            }
        }
        if (M(State.Smoking) > 0.05f) for (b.Smokes += dt * see * 11 * M(State.Smoking); b.Smokes >= 1; b.Smokes--) { int i = Any(); if (b.Spots[i].Out.Y < -0.2f) i = Any(); Smoke(At(i), new Vector3(0.15f * N(), R(0.5f, 1) * slow, 0.15f * N()), 0.07f * unit, R(0.26f, 0.46f) * unit, R(1.8f, 3.4f) * slow, Grey * R(0.6f, 1.1f), 0.42f * M(State.Smoking), 0.12f * slow, 0, Pic.Wisp, 0, 0.6f); }
        if (M(State.Hot) > 0.2f) for (b.Smokes += dt * see * 14 * M(State.Hot) * Num.Clamp01(A(State.Hot) / 2); b.Smokes >= 1; b.Smokes--) { int i = Any(); if (b.Spots[i].Out.Y < -0.3f) i = Any(); if (b.Spots[i].Chars) Smoke(At(i), new Vector3(0.12f * N(), R(0.6f, 1) * slow, 0.12f * N()), 0.05f * unit, R(0.2f, 0.36f) * unit, R(1.6f, 3) * slow, Grey * R(0.5f, 1), 0.4f * M(State.Hot), 0.15f * slow, 0, Pic.Wisp, 0, 0.6f); }   // what burns does not glow, it chars
        if (M(State.Hot) > 0.4f) for (b.Mist += dt * see * 1.2f; b.Mist >= 1; b.Mist--) Smoke(At(Any()), new Vector3(0.1f * N(), 0.8f * slow, 0.1f * N()), 0.04f * unit, R(0.14f, 0.24f) * unit, R(1, 1.8f) * slow, Grey * 1.4f, 0.22f, 0.2f * slow, 0, Pic.Wisp, 0, 0.6f);
        if (M(State.Frozen) > 0.1f) for (b.Mist += dt * see * 5 * M(State.Frozen); b.Mist >= 1; b.Mist--) { var p = At(Any()); Smoke(p, new Vector3(0.12f * N(), -0.12f * slow, 0.12f * N()), 0.07f * unit, R(0.18f, 0.32f) * unit, R(1.6f, 3) * slow, White, 0.13f, -0.06f * slow, 0, Pic.Wisp, 0, 0.8f); }
        if (M(State.Wet) > 0.05f) for (b.Drops += dt * see * Math.Clamp(16 + 5 * size, 16, 50) * M(State.Wet); b.Drops >= 1; b.Drops--) { int i = Any(); if (b.Spots[i].Out.Y > 0.3f) continue; var p = At(i); float g = Ground(p.X, p.Z), fall = MathF.Sqrt(MathF.Max(0.02f, 2 * (p.Y - g) / 9.8f)); Sparks.Add(p, Vector3.Down * 0.05f, fall + 0.18f, 0.0045f + 0.003f * MathF.Sqrt(unit), new Color(0.70f, 0.82f, 0.92f), 2 - 1.5f * Night, 9.8f, 0, g + 0.01f, 0.03f); }
        if (M(State.Charged) > 0.05f && Calm >= 1) for (b.Bolts += dt * see * 9 * M(State.Charged); b.Bolts >= 1; b.Bolts--)
        {
            int i = -1, j = -1; float t = A(State.Charged), best = 1e9f; for (int k = 0; k < 6 && i < 0; k++) { int q = Any(); if (b.Spots[q].Current < t) i = q; } if (i < 0) continue; var p = At(i); for (int k = 0; k < 10; k++) { int q = Any(); if (q == i || b.Spots[q].Current >= t) continue; float d = p.DistanceTo(At(q)); if (d > 0.10f * size && d < best) { best = d; j = q; } }
            if (j >= 0 && best < 0.6f * size) Leap(p + place.Basis.Orthonormalized() * b.Spots[i].Out * 0.01f * size, At(j) + place.Basis.Orthonormalized() * b.Spots[j].Out * 0.01f * size, 0.7f * M(State.Charged));
        }
        if (M(State.Charged) > 0.3f && Calm >= 1 && U() < 2.2f * dt) foreach (var o in ailing)   // to the next body that carries a current
        {
            if (o == b || o.Of(State.Charged) < 0.2f || o.Spots.Length == 0) continue; var q = o.Place(); float gap = q.Origin.DistanceTo(place.Origin); if (gap > size + o.Size * q.Basis.Scale.X) continue; int i = Any(), j = Math.Min(o.Spots.Length - 1, (int)(U() * o.Spots.Length)); if (b.Spots[i].Current < A(State.Charged) && o.Spots[j].Current < o.Age[(int)State.Charged]) { Leap(At(i), o.Live != null ? o.Live(j) : q * o.Spots[j].At, M(State.Charged)); break; }
        }
    }
}
