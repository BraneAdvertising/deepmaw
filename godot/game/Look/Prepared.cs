using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;
using FileAccess = Godot.FileAccess;

namespace Deepmaw;

/// <summary>The big pictures of monsters and sea animals are in the package as small .webp and .jpg files (tools/port/slim.py). At the very first start the PC packs them for its graphics card, on all cores, into one file in the player's folder,
/// which is laid over the package at every start: from then on the engine finds them where it expects them, and nothing else in the game knows about it. The monsters lie there as .glb files and are joined at the same time (KaijuBake.cs). A working copy has no list and needs none of this.</summary>
public static class Prepared
{
    const string List = "res://packed/list.json"; sealed record Entry(string From, string To, int W, int H, bool Two, long At, int Size);
    static string id; static readonly List<Entry> all = new(); static long whole; static int done; static readonly List<string> forms = new();
    /// <summary>Where the monsters lie that this PC has joined (KaijuBake.Save); null in a working copy.</summary>
    public static string Forms { get; private set; } static Exception fault;

    /// <summary>True if everything is there (or nothing is needed). False: call Make first.</summary>
    public static bool Mount()
    {
        if (id == "" || !FileAccess.FileExists(List)) return true; if (id == null) Read(); if (!FileAccess.FileExists(Place)) return false; using (var f = FileAccess.Open(Place, FileAccess.ModeFlags.Read)) if (f == null || (long)f.GetLength() != whole) return false; foreach (var n in forms) if (!FileAccess.FileExists(Own + n + ".scn")) return false;
        if (!ProjectSettings.LoadResourcePack(Place)) return false; GD.Print($"PREPARED {all.Count} pictures and {forms.Count} monsters are there"); Forms = forms.Count > 0 ? Own : null; id = ""; return true;
    }
    static string Own => $"user://monsters-{id}/"; static string Place => $"user://pictures-{id}.pck";
    static void Read()
    {
        var d = Json.ParseString(FileAccess.GetFileAsString(List)).AsGodotDictionary(); id = d["id"].AsString(); foreach (var n in d["forms"].AsStringArray()) forms.Add(n); long names = 4; var got = d["files"].AsGodotArray(); foreach (var q in got) names += 4 + Pad(Encoding.UTF8.GetByteCount(q.AsGodotDictionary()["to"].AsString())) + 36;
        long at = Head; foreach (var q in got) { var e = q.AsGodotDictionary(); int w = e["w"].AsInt32(), h = e["h"].AsInt32(), n = 52 + Blocks.Size(w, h); all.Add(new(e["from"].AsString(), e["to"].AsString(), w, h, e["two"].AsBool(), at, n)); at += (n + 15) / 16 * 16; } whole = at + names;
    }
    const int Head = 112; static int Pad(int n) => (n + 3) / 4 * 4;

    /// <summary>Shows how far it is, does the work beside the pictures, then calls then.</summary>
    public static async void Make(Node on, Action then)
    {
        var l = new CanvasLayer { Layer = 100 }; on.AddChild(l); var back = new ColorRect { Color = new Color(0.02f, 0.05f, 0.07f) }; l.AddChild(back); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var mid = new CenterContainer(); back.AddChild(mid); mid.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) }; box.AddThemeConstantOverride("separation", 16); mid.AddChild(box); var text = new Label { Text = "Preparing the pictures for your graphics card.\nOnly at the first start.", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart }; text.AddThemeFontSizeOverride("font_size", 24); box.AddChild(text);
        var bar = new ProgressBar { MaxValue = all.Count + 8 * forms.Count, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 14) }; box.AddChild(bar); var t = System.Diagnostics.Stopwatch.StartNew(); string to = ProjectSettings.GlobalizePath(Place), dir = Path.GetDirectoryName(to); fault = null; done = 0; var work = Task.Run(() => Work(to, dir));
        while (!work.IsCompleted) { bar.Value = done; await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); }
        // the monsters' meshes: about a quarter of a second each, on this thread, because the engine has to be asked for every one
        if (fault == null) try
            {
                foreach (string d in DirAccess.GetDirectoriesAt("user://")) if (d.StartsWith("monsters-") && $"user://{d}/" != Own) try { Directory.Delete(ProjectSettings.GlobalizePath("user://" + d), true); } catch (IOException) { /* another game is using it */ } DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Own));
                foreach (var n in forms) { bar.Value = done += 8; await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); if (FileAccess.FileExists(Own + n + ".scn")) continue; var e = KaijuBake.Save(KaijuBake.Read(FileAccess.GetFileAsBytes($"res://packed/{n}.glb")), Own + "part.scn"); if (e == Error.Ok) e = DirAccess.RenameAbsolute(Own + "part.scn", Own + n + ".scn"); if (e != Error.Ok) throw new Exception($"{n}: {e}"); }
            }
            catch (Exception e) { fault = e; }
        if (fault == null && Mount()) { GD.Print($"PREPARED {all.Count} pictures in {t.Elapsed.TotalSeconds:F1} s, {whole / 1048576} MB in {to}"); l.QueueFree(); then(); return; }
        GD.PrintErr($"ERROR preparing the pictures: {fault?.Message ?? "the file cannot be read back"}"); text.Text = $"The pictures could not be written to\n{dir}\n\n{fault?.Message}\n\nThe game needs {whole / 1048576 + 50} MB of free space there. Please make room and start it again."; bar.Hide();
        var end = new Button { Text = "Close" }; box.AddChild(end); end.Pressed += () => on.GetTree().Quit();
    }
    static void Work(string to, string dir)
    {
        string part = $"{to}.{System.Environment.ProcessId}.part"; try
        {
            Directory.CreateDirectory(dir); foreach (var old in Directory.GetFiles(dir, "pictures-*")) if (old != to) try { File.Delete(old); } catch (IOException) { /* another game is using it */ }
            using (var f = new FileStream(part, FileMode.Create, System.IO.FileAccess.Write))
            {
                f.SetLength(whole); var gate = new Lock(); void Put(long at, ReadOnlySpan<byte> b) { lock (gate) { f.Position = at; f.Write(b); } }
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(all, true), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount - 1) }, e =>
                {
                    using var i = Read(FileAccess.GetFileAsBytes("res://" + e.From), e.From); if (i.GetWidth() != e.W || i.GetHeight() != e.H) throw new Exception($"{e.From}: another size"); i.Convert(Image.Format.Rgba8); i.GenerateMipmaps(e.Two);
                    var o = new byte[e.Size]; Ctex(o, e); Blocks.Pack(i.GetData(), e.W, e.H, e.Two, o.AsSpan(52)); Put(e.At, o); Interlocked.Increment(ref done);
                });
                Put(0, Index());
                long dirAt = all.Count > 0 ? all[^1].At + (all[^1].Size + 15) / 16 * 16 : Head; Put(dirAt, Names());
            }
            File.Move(part, to, true);
        }
        catch (Exception e) { fault = e is AggregateException a ? a.InnerException : e; try { File.Delete(part); } catch (Exception) { /* nothing more can be done */ } }
    }
    public static Image Read(byte[] b, string name) { var i = new Image(); var e = name.EndsWith(".webp") ? i.LoadWebpFromBuffer(b) : name.EndsWith(".png") ? i.LoadPngFromBuffer(b) : i.LoadJpgFromBuffer(b); if (e != Error.Ok) throw new Exception($"{name}: {e}"); return i; }

    // ---------------------------------------------------------------- the engine's own file formats (4.8)
    /// <summary>What stands before the blocks in a .ctex file.</summary>
    static void Ctex(byte[] o, Entry e)
    {
        using var w = new BinaryWriter(new MemoryStream(o)); int mips = 0; for (int s = Math.Max(e.W, e.H); s > 1; s /= 2) mips++; w.Write("GST2"u8); w.Write(1); w.Write(e.W); w.Write(e.H); w.Write(0x8800000); w.Write(-1); w.Write(0); w.Write(0); w.Write(0);
        w.Write(0); w.Write((ushort)e.W); w.Write((ushort)e.H); w.Write(mips); w.Write((int)(e.Two ? Image.Format.RgtcRg : Image.Format.BptcRgba));
    }
    static byte[] Index()
    {
        var o = new byte[Head]; using var w = new BinaryWriter(new MemoryStream(o)); var v = Engine.GetVersionInfo(); w.Write("GDPC"u8); w.Write(4); w.Write(v["major"].AsInt32()); w.Write(v["minor"].AsInt32()); w.Write(0); w.Write(2 /* places count from the next number */); w.Write(0L); w.Write(all[^1].At + (all[^1].Size + 15) / 16 * 16); return o;
    }
    static byte[] Names()
    {
        var m = new MemoryStream(); using var w = new BinaryWriter(m); w.Write(all.Count); foreach (var e in all) { var n = Encoding.UTF8.GetBytes(e.To); w.Write(Pad(n.Length)); w.Write(n); for (int i = n.Length; i < Pad(n.Length); i++) w.Write((byte)0); w.Write(e.At); w.Write((long)e.Size); w.Write(new byte[16]); w.Write(0); } w.Flush(); return m.ToArray();
    }
}
