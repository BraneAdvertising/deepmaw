using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The houses between the eye and the hero get a round window, so that the eye need not go away for a house (Camera/ChaseCamera.cs). Only those that stand in the way or hold the eye are drawn with the program that can be cut (city/ruin_window); all others keep theirs.
/// A house that is still whole is drawn as rooms for that time, with floors and far walls; its front is the same text, so the change is not seen. Its shadow goes on being thrown by whoever drew it whole.</summary>
public partial class HouseView
{
    sealed class Cut { public int Id; public MeshInstance3D Node; /* a whole house as rooms; null for one that is torn: that has its own */ public ArrayMesh Mesh; public bool Asked, Wanted, Shown /* its own node is up and the whole one is out of the picture */, Torn; public float Open, Used; public bool Whole; /* it stands right before the eye: a hole in it would be a porthole, so all of it goes */ }
    sealed class Room1 { public int Id; public Building Is; public readonly RuinMesh Mesh = new(2048); public readonly Ruin Ruin = new(); public ArrayMesh Made; }
    readonly Dictionary<int, Cut> cuts = new(); readonly ConcurrentQueue<Room1> cutDone = new(); readonly Stack<Room1> cutIdle = new(); ShaderMaterial windowed; World world; static HouseView now; int cutAsked;
    /// <summary>Takes a whole house out of the picture but not its shadow and lets its box hide nothing, or puts it back.</summary>
    public Action<int, bool> Cutter;
    /// <summary>Are the houses of this world drawn here, so that they give way before the eye?</summary>
    public static bool Yields(World w) => w != null && now != null && now.world == w && now.windowed != null;
    /// <summary>For checks: does a house that is not cut open stand between the two points?</summary>
    public static bool Hides(World w, Vector3 eye, Vector3 hero) { if (w.Town == null) return false; bool has = Yields(w); for (int i = 0; i < 64; i++) { var q = eye.Lerp(hero, i / 64f); if (w.Town.Solid(q.X, q.Y, q.Z) && !(has && now.Through(q))) return true; } return false; }
    /// <summary>For checks: is this point in a house that has its window open?</summary>
    public static bool Clear(World w, Vector3 q) => Yields(w) && now.Through(q);
    bool Through(Vector3 q) { foreach (var c in cuts.Values) if (c.Open > 0.5f) { var b = world.Town.Buildings[c.Id]; if (MathF.Abs(q.X - b.X) <= b.W / 2 + 0.1f && MathF.Abs(q.Z - b.Z) <= b.D / 2 + 0.1f) return true; } return false; }
    /// <summary>For checks: so many windows are open, and the most there ever were at once.</summary>
    public static int Windows => now?.open ?? 0; public static int MostWindows => now?.mostOpen ?? 0; int open, mostOpen, cutMade; float fallen; int cutSlow, cutTimes; double cutWorst, cutAll;
    const int Many = 10; const float Fade = 0.18f; public const float Wide = 1.6f; readonly (int id, float d)[] best = new (int, float)[Many]; readonly int[] near = new int[64]; readonly HashSet<int> met = new(); readonly List<int> old = new();

    /// <summary>Once per picture, after Draw. eye: where the picture is taken from, hero: the middle of the one it follows, r its size; on: false while another camera is at work.</summary>
    public void Look(Vector3 eye, Vector3 hero, float r, float dt, bool on, bool wait = false)
    {
        if (windowed == null || world?.Town is not { } t) return; var from = System.Diagnostics.Stopwatch.GetTimestamp(); var way = hero - eye; float far = way.Length(); int n = 0; met.Clear(); foreach (var c in cuts.Values) c.Wanted = false;
        if (on && far > 0.5f * r) for (int i = 0; i <= 16; i++)
            {
                var q = eye + way * ((1 - 0.4f * r / far) * (i / 16f)); int k = t.Near(q.X, q.Z, 2.6f * r, near); for (int j = 0; j < k; j++) if (met.Add(near[j]))
                    {
                        int id = near[j]; var b = t.Buildings[id]; if (b.Y + b.H < 0.5f || r > 14 && b.Y + b.H < hero.Y - 0.2f * r /* it hides the feet at most: cut open it would only look like a black box without a roof */) continue; float d = 1e9f, close = 1e9f; for (int s = 0; s <= 16; s++) { var p = eye + way * ((1 - 0.4f * r / far) * (s / 16f)); float x = MathF.Max(0, MathF.Abs(p.X - b.X) - b.W / 2), z = MathF.Max(0, MathF.Abs(p.Z - b.Z) - b.D / 2), y = MathF.Max(0, MathF.Max(p.Y - b.Y - b.H - 6 /* the machines and tanks on its roof */, b.Y - p.Y)); float e = MathF.Sqrt(x * x + y * y + z * z); d = MathF.Min(d, e); if (s <= 15) close = MathF.Min(close, e / r - 1.6f + 0.095f * s); }   /* how much nearer than it may be: 1.6 R beside the eye, 0.4 R close to the hero */
                        d /= r; if (d > 2.6f) continue; bool torn = Torn(id, out _); if (!cuts.TryGetValue(id, out var c)) { if (torn && d > 1.6f) continue; cuts[id] = c = new Cut { Id = id }; } c.Used = breakingTime; if (close < 0) c.Whole = true; else if (close > 0.4f || c.Open <= 0) c.Whole = false;
                        if (!torn && !c.Asked && cutAsked < 4) { c.Asked = true; cutAsked++; var job = cutIdle.Count > 0 ? cutIdle.Pop() : new Room1(); job.Id = id; job.Is = b; Masons.Do(() => { try { var h = new House(job.Id, job.Is); job.Ruin.Build(h, h.Cells, job.Mesh, false); job.Made = Hand(job.Mesh); } catch (Exception e) { GD.PrintErr($"ERROR window of house {job.Id}: {e}"); job.Made = new ArrayMesh(); } cutDone.Enqueue(job); }); }
                        if (d > (c.Open > 0 ? 1.9f : 1.6f) /* before the wall comes between the two: it takes a moment to open */) continue; if (c.Whole) d -= 9; /* those first, when there are more than can be shown: one of them may hold the eye */ int at = n; while (at > 0 && best[at - 1].d > d) { if (at < Many) best[at] = best[at - 1]; at--; } if (at < Many) { best[at] = (id, d); if (n < Many) n++; }
                    }
            }
        for (int i = 0; i < n; i++) cuts[best[i].id].Wanted = true; if (wait) while (cutDone.Count < cutAsked) System.Threading.Thread.Sleep(1);
        for (int k = wait ? 99 : 1; k > 0 && cutDone.TryDequeue(out var j); k--) { cutAsked--; cutMade++; if (cuts.TryGetValue(j.Id, out var c) && c.Mesh == null) c.Mesh = j.Made; else j.Made.Dispose(); j.Made = null; cutIdle.Push(j); }
        windowed.SetShaderParameter(Names.Of("match_time"), breakingTime); windowed.SetShaderParameter(Names.Of("window_to"), hero); windowed.SetShaderParameter(Names.Of("window_wide"), Wide * r); falling.SetShaderParameter(Names.Of("window_to"), hero); falling.SetShaderParameter(Names.Of("window_wide"), Wide * r); heaped.SetShaderParameter(Names.Of("window_to"), hero); heaped.SetShaderParameter(Names.Of("window_wide"), 0.8f * Wide * r); heaped.SetShaderParameter(Names.Of("window"), fallen); falling.SetShaderParameter(Names.Of("window"), fallen = wait && on ? 1 : Mathf.MoveToward(fallen, on ? 1 : 0, dt / Fade)); /* what falls out of a house in the way hid the hero as before */ open = 0; old.Clear();
        foreach (var c in cuts.Values)
        {
            bool gone = t.Buildings[c.Id].Down > 0; if (gone && c.Open > 0 && drawn.TryGetValue(c.Id, out var last) && breaking.Houses.TryGetValue(c.Id, out var is1) && last.Version != is1.Version) c.Wanted = true; /* it has come down as a whole, but its last picture is still up until the new one is made: without its window it stood before the hero for a moment, whole and solid */ if (Torn(c.Id, out var d)) { if (c.Shown) { c.Node.QueueFree(); c.Node = null; c.Shown = false; } /* something has bitten into it meanwhile: from now on its own picture has the window */ if (!c.Torn && (c.Wanted || c.Open > 0)) { c.Torn = true; Dress(d, true); } }
            else if (gone) { if (c.Shown) c.Node.QueueFree(); old.Add(c.Id); continue; }
            else if (c.Wanted && !c.Shown && c.Mesh != null) { c.Node ??= Rooms(c); c.Node.Visible = c.Shown = true; Cutter?.Invoke(c.Id, true); }
            if (c.Shown || c.Torn) { float goal = !c.Wanted ? 0 : c.Whole ? 2 : 1; c.Open = wait && c.Wanted ? goal : Mathf.MoveToward(c.Open, goal, dt / Fade); float o = MathF.Min(c.Open, 1), u = c.Open > 1 ? 1 + 24 * (c.Open - 1) * (c.Open - 1) : o * o * (3 - 2 * o); if (c.Torn) { d.Node.SetInstanceShaderParameter(Names.Of("window"), u); d.Plain.SetInstanceShaderParameter(Names.Of("window"), u); } else c.Node.SetInstanceShaderParameter(Names.Of("window"), u); if (c.Open > 0) open++; }
            if (!c.Wanted && c.Open <= 0) { if (c.Torn) { Dress(d, false); c.Torn = false; } if (c.Shown) { c.Node.Visible = c.Shown = false; Cutter?.Invoke(c.Id, false); } if (breakingTime - c.Used > 12 && (!c.Asked || c.Mesh != null)) old.Add(c.Id); }
        }
        float most = 0; foreach (var c in cuts.Values) if (c.Shown || c.Torn) most = MathF.Max(most, c.Open); RenderingServer.GlobalShaderParameterSet(Names.Of("look_open"), new Vector4((eye.X + hero.X) / 2, (eye.Z + hero.Z) / 2, MathF.Max(1.3f * far, 1), MathF.Min(most, 1)));
        foreach (int id in old) { var c = cuts[id]; if (c.Node != null && !c.Shown) c.Node.QueueFree(); c.Mesh?.Dispose(); cuts.Remove(id); }
        mostOpen = Math.Max(mostOpen, open); double ms = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds; cutWorst = Math.Max(cutWorst, ms); cutAll += ms; cutTimes++; if (ms > 2) { cutSlow++; if (Main.Arg("windows") != null) GD.Print($"WINDOWS {ms:F1} ms at {breakingTime:F2} s, {open} open"); }
    }
    bool Torn(int id, out Drawn d) => drawn.TryGetValue(id, out d) && d.Node != null;
    MeshInstance3D Rooms(Cut c) { var b = world.Town.Buildings[c.Id]; var n = new MeshInstance3D { Position = new(b.X, b.Y, b.Z), Mesh = c.Mesh, MaterialOverride = windowed, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; (c.Id < Here ? Home : this).AddChild(n); n.SetInstanceShaderParameter(Names.Of("house"), look(c.Id)); n.SetInstanceShaderParameter(Names.Of("house_turn"), (float)Kind.Turn(b.Shape)); return n; }
    /// <summary>A torn house: always with all that is in it while it has a window, or one would look into a bare shell.</summary>
    void Dress(Drawn d, bool on) { d.Node.MaterialOverride = d.Plain.MaterialOverride = on ? windowed : null; d.Plain.Visible = !on; if (on) d.Node.VisibilityRangeEnd = 0; else Reach(d); }
}
