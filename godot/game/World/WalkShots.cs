using System; using System.Collections.Generic; using System.Globalization; using System.Linq;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>Many pictures from one start, to walk a way by eye: -- --shot=x --walkshots=folder --stops="x,z,size R,yaw;..." The hero is set down at each place, looks along yaw (0 = +Z) and the picture is taken behind it once it has settled. A fifth number: the nearest islet is swallowed and has been flying for so many seconds.</summary>
public partial class WalkShots : Node
{
    readonly Main main; readonly string dir; readonly List<float[]> stops; int i, wait = -1; bool busy;
    public WalkShots() { }
    public WalkShots(Main m, string d) { main = m; dir = d; ProcessPriority = -5; System.IO.Directory.CreateDirectory(d); stops = (Main.Arg("stops") ?? "0,560,0.4,3.14").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(',').Select(q => float.Parse(q, CultureInfo.InvariantCulture)).ToArray()).ToList(); }
    void Set(float[] s)
    {
        var p = main.Player; p.X = p.PrevX = s[0]; p.Z = p.PrevZ = s[1]; p.R = p.PrevR = s[2]; p.Mass = Growth.MassOf(s[2]); p.PeakR = MathF.Max(p.PeakR, s[2]); p.Form = Growth.Form(p.PeakR); p.Y = p.PrevY = main.World.Island.HeightAt(s[0], s[1]); p.Yaw = p.PrevYaw = s[3]; p.Vx = p.Vz = p.Vy = 0; p.Air = false; if (GetViewport().GetCamera3D() is ChaseCamera c) c.Yaw = s[3];
    }
    public override void _Process(double delta)
    {
        if (busy) return; if (i >= stops.Count) { QuitGuard.Now(GetTree()); busy = true; return; }
        if (wait < 0) { Set(stops[i]); wait = 9; return; } if (wait == 2 && stops[i].Length > 4) Swallow(stops[i][4]); if (--wait == 0) Take(); else if (GetViewport().GetCamera3D() is ChaseCamera c) c.Yaw = stops[i][3];
    }
    void Swallow(float s)
    {
        var p = main.Player; int best = -1; float bd = 1e18f; foreach (var q in main.World.Isles.Islets) if (q.Food >= 0 && main.World.Food.Alive[q.Food]) { float d = (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z); if (d < bd) { bd = d; best = q.Food; } }
        if (best < 0) return; var f = main.World.Food; f.Alive[best] = false; main.Isles.Apply(new() { new SimEvent(EventKind.Eat, f.X[best], 0, f.Z[best], 60, p.Id, best) }); main.Isles.Follow(s);
    }
    async void Take()
    {
        busy = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"{dir}/{i:00}.png"); var p = main.Player;
        GD.Print($"PLACE {i:00} at {p.X:F0},{p.Z:F0} R {p.R:F2} draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}"); i++; wait = -1; busy = false;
    }
}
