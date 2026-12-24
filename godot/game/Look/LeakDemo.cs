// Is a mesh given back? $GODOT [--headless] --path godot res://demo/leak.tscn : main memory while 6000 meshes are made on worker threads and dropped at once.
using System; using System.Threading.Tasks; using Godot;
namespace Deepmaw;
public partial class LeakDemo : Node3D
{
    int turn; MeshInstance3D node; readonly System.Collections.Concurrent.ConcurrentQueue<ArrayMesh> done = new(); int busy;
    public override void _Ready() => AddChild(node = new MeshInstance3D());
    public override void _Process(double dt)
    {
        while (done.TryDequeue(out var m)) { busy--; node.Mesh = m; m.Dispose(); turn++; if (turn % 1000 == 0) GD.Print($"LEAK {turn}: {System.Environment.WorkingSet / 1048576} MB, engine says {OS.GetStaticMemoryUsage() / 1048576}, objects {Performance.GetMonitor(Performance.Monitor.ObjectCount)}"); }
        if (turn >= 6000) { GetTree().Quit(); return; }
        while (busy < 8) { busy++; bool here = Main.Arg("here") != null; if (here) done.Enqueue(One()); else Task.Run(() => done.Enqueue(One())); }
    }
    static ArrayMesh One()
    {
        int n = 4000 + Random.Shared.Next(8000); var p = new Vector3[n]; var c = new float[n * 4]; var ix = new int[n * 3]; for (int i = 0; i < n; i++) p[i] = new(i % 100, i / 100, 0); for (int i = 0; i < ix.Length; i++) ix[i] = i % n;
        using var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[0] = p; a[1] = p; a[(int)Mesh.ArrayType.Custom0] = c; a[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); return m;
    }
}
