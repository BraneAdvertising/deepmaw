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
        if (id == "" || !FileAccess.FileExists(List)) return true; if (id == null) Read(); foreach (string at in Places()) if (Mount(at)) return true; return false;
    }
    static bool Mount(string at)
    {
        try { if (!File.Exists(Pictures(at)) || new FileInfo(Pictures(at)).Length != whole) return false; foreach (var n in forms) if (!File.Exists(Monsters(at) + n + ".scn")) return false; } catch (Exception) { return false; }
        if (!ProjectSettings.LoadResourcePack(Pictures(at))) return false; GD.Print($"PREPARED {all.Count} pictures and {forms.Count} monsters are there"); Forms = forms.Count > 0 ? Monsters(at) : null; id = ""; return true;
    }
    /// <summary>Where they may lie, in this order: the player's folder, beside the game, the folder for passing files. The first one that takes them is used.</summary>
    static IEnumerable<string> Places() { yield return OS.GetUserDataDir(); string own = null, temp = null; try { own = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "prepared"); temp = Path.Combine(Path.GetTempPath(), "DEEPMAW-game"); } catch (Exception) { /* a system without them */ } if (own != null) yield return own; if (temp != null) yield return temp; }
    static string Pictures(string at) => Path.Combine(at, $"pictures-{id}.pck").Replace('\\', '/'); static string Monsters(string at) => Path.Combine(at, $"monsters-{id}").Replace('\\', '/') + "/";
    static void Read()
    {
        var d = Json.ParseString(FileAccess.GetFileAsString(List)).AsGodotDictionary(); id = d["id"].AsString(); foreach (var n in d["forms"].AsStringArray()) forms.Add(n); long names = 4; var got = d["files"].AsGodotArray(); foreach (var q in got) names += 4 + Pad(Encoding.UTF8.GetByteCount(q.AsGodotDictionary()["to"].AsString())) + 36;
        long at = Head; foreach (var q in got) { var e = q.AsGodotDictionary(); int w = e["w"].AsInt32(), h = e["h"].AsInt32(), n = 52 + Blocks.Size(w, h); all.Add(new(e["from"].AsString(), e["to"].AsString(), w, h, e["two"].AsBool(), at, n)); at += (n + 15) / 16 * 16; } whole = at + names;
    }
    const int Head = 112; static int Pad(int n) => (n + 3) / 4 * 4;

    static volatile bool stop; static Task work;
    /// <summary>Shows how far it is, does the work beside the pictures, then calls then. If no place takes the files it says why, and the player can try again.</summary>
    public static async void Make(Node on, Action then)
    {
        var l = new CanvasLayer { Layer = 100 }; on.AddChild(l); var back = new ColorRect { Color = new Color(0.02f, 0.05f, 0.07f) }; l.AddChild(back); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); var mid = new CenterContainer(); back.AddChild(mid); mid.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) }; box.AddThemeConstantOverride("separation", 16); mid.AddChild(box); const string Wait = "Preparing the pictures for your graphics card.\nOnly at the first start."; var text = new Label { Text = Wait, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart }; text.AddThemeFontSizeOverride("font_size", 24); box.AddChild(text);
        var bar = new ProgressBar { MaxValue = all.Count + 8 * forms.Count, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 14) }; box.AddChild(bar); var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Visible = false }; row.AddThemeConstantOverride("separation", 24); box.AddChild(row); var again = new Button { Text = "Try again" }; row.AddChild(again); var end = new Button { Text = "Close" }; row.AddChild(end); end.Pressed += () => on.GetTree().Quit(); bool pressed = false; again.Pressed += () => pressed = true;
        // the window is closed half way: the threads must be done with the engine before it goes; what was begun is thrown away at the next start
        void Leave() { stop = true; try { work?.Wait(5000); } catch (Exception) { /* it was stopped */ } } on.TreeExiting += Leave;
        while (true)
        {
            var t = System.Diagnostics.Stopwatch.StartNew(); var why = new List<string>(); foreach (string at in Places())
            {
                string bad = null; done = 0;
                // a double click starts two copies: one prepares, the other waits for what it makes. The system lets go of the lock when a copy ends, however it ends
                using var alone = await Turn(on, at, text); text.Text = Wait; if (alone.Waited && Mount(at)) { on.TreeExiting -= Leave; GD.Print($"PREPARED by another copy of the game, waited {t.Elapsed.TotalSeconds:F0} s"); l.QueueFree(); then(); return; }
                try { bad = Room(at); } catch (Exception e) { bad = Say(e); }
                if (bad == null)
                {
                    fault = null; work = Task.Run(() => Work(Pictures(at), at)); while (!work.IsCompleted) { bar.Value = done; await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); }
                    // the monsters' meshes: about a quarter of a second each, on this thread, because the engine has to be asked for every one
                    if (fault == null) try
                        {
                            string to = Monsters(at), part = to + "part.scn"; Directory.CreateDirectory(to);
                            foreach (var n in forms) { bar.Value = done += 8; await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); if (File.Exists(to + n + ".scn")) continue; var e = KaijuBake.Save(KaijuBake.Read(FileAccess.GetFileAsBytes($"res://packed/{n}.glb")), part); if (e != Error.Ok) throw new IOException($"a monster could not be saved ({e})"); File.Move(part, to + n + ".scn", true); }
                        }
                        catch (Exception e) { fault = e; }
                    if (fault == null && Mount(at)) { on.TreeExiting -= Leave; GD.Print($"PREPARED {all.Count} pictures in {t.Elapsed.TotalSeconds:F1} s, {whole / 1048576} MB in {Pictures(at)}"); l.QueueFree(); then(); return; }
                    bad = fault != null ? Say(fault) : "what was written there cannot be read back"; Clean(at);
                }
                why.Add($"{at}\n{bad}"); GD.Print($"NOT PREPARED in {at}: {bad}");
            }
            text.Text = $"DEEPMAW has to put {whole / 1048576 + Meshes} MB of prepared pictures on this computer once, and none of these folders took them:\n\n{string.Join("\n\n", why)}\n\nPlease make room and try again, or unpack the game into another folder."; text.AddThemeFontSizeOverride("font_size", 18); bar.Hide(); row.Show(); again.GrabFocus();
            pressed = false; while (!pressed) await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); row.Hide(); bar.Show(); text.Text = Wait; text.AddThemeFontSizeOverride("font_size", 24);
        }
    }
    sealed class Lock1 : IDisposable { public FileStream File; public bool Waited; public void Dispose() => File?.Dispose(); }
    /// <summary>Waits until no other copy of the game is at work in this folder, at most a quarter of an hour. Whoever holds the lock may tidy up: every .part there belongs to a copy that is gone.</summary>
    static async Task<Lock1> Turn(Node on, string at, Label text)
    {
        var k = new Lock1(); var t = System.Diagnostics.Stopwatch.StartNew(); while (t.Elapsed.TotalMinutes < 15)
        {
            try { Directory.CreateDirectory(at); k.File = new FileStream(Path.Combine(at, "preparing.lock"), FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None); return k; }
            catch (IOException e) when ((e.HResult & 0xffff) is 32 or 33 or 11 or 35) { if (!k.Waited) { k.Waited = true; GD.Print($"WAITING: another copy of the game is preparing the pictures in {at}"); text.Text = "Another copy of the game is open and is preparing the pictures.\nThis one goes on when it is done."; } }
            catch (Exception) { return k; /* the folder cannot be written: Room says so in words */ }
            await on.ToSignal(on.GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        }
        return k;
    }
    const int Meshes = 90;   // MB for the joined monsters and a little air
    /// <summary>Null if there is room and the folder can be written, else what is wrong.</summary>
    static string Room(string at)
    {
        Directory.CreateDirectory(at); string probe = Path.Combine(at, $"probe-{System.Environment.ProcessId}.tmp"); File.WriteAllText(probe, "x"); File.Delete(probe); long need = whole + Meshes * 1048576L; try { if (File.Exists(Pictures(at))) need -= whole; long free = new DriveInfo(Path.GetFullPath(at)).AvailableFreeSpace; if (free < need) return $"only {free / 1048576} MB are free"; } catch (ArgumentException) { /* a network folder tells nothing about its room */ } catch (IOException) { } return null;
    }
    static string Say(Exception e) => e is UnauthorizedAccessException ? "this folder may not be written" : (e.HResult & 0xffff) is 112 or 39 or 28 && e is IOException ? "the disk is full" : e.Message;
    /// <summary>Half finished things take room and help nobody.</summary>
    static void Clean(string at) { try { foreach (var f in Directory.GetFiles(at, "pictures-*")) File.Delete(f); if (Directory.Exists(Monsters(at))) Directory.Delete(Monsters(at), true); } catch (Exception) { /* then it stays */ } }
    static void Work(string to, string dir)
    {
        string part = $"{to}.{System.Environment.ProcessId}.part"; try
        {
            // what another version or a start that was broken off left here
            foreach (var old in Directory.GetFiles(dir, "pictures-*")) if (Path.GetFileName(old) != Path.GetFileName(to)) try { File.Delete(old); } catch (Exception) { /* another game is using it */ } foreach (var old in Directory.GetDirectories(dir, "monsters-*")) if (Path.GetFileName(old) != $"monsters-{id}") try { Directory.Delete(old, true); } catch (Exception) { }
            using (var f = new FileStream(part, FileMode.Create, System.IO.FileAccess.Write))
            {
                f.SetLength(whole); var gate = new Lock(); void Put(long at, ReadOnlySpan<byte> b) { lock (gate) { f.Position = at; f.Write(b); } }
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(all, true), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, System.Environment.ProcessorCount - 1) }, (e, now) =>
                {
                    if (stop) { now.Stop(); return; } using var i = Read(FileAccess.GetFileAsBytes("res://" + e.From), e.From); if (i.GetWidth() != e.W || i.GetHeight() != e.H) throw new Exception($"{e.From}: another size"); i.Convert(Image.Format.Rgba8); i.GenerateMipmaps(e.Two);
                    var o = new byte[e.Size]; Ctex(o, e); Blocks.Pack(i.GetData(), e.W, e.H, e.Two, o.AsSpan(52)); Put(e.At, o); Interlocked.Increment(ref done);
                });
                if (stop) throw new OperationCanceledException(); Put(0, Index()); long dirAt = all.Count > 0 ? all[^1].At + (all[^1].Size + 15) / 16 * 16 : Head; Put(dirAt, Names()); f.Flush(true);   // on the disk before it gets its name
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
