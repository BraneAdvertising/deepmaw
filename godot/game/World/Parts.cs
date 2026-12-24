using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw;

/// <summary>What each part of the picture costs: `--shot=... --parts` hides one part after the other and prints what is missing then, for the camera and for the shadows.</summary>
public static class Parts
{
    static (int tri, int calls, int shTri, int shCalls) Now(Viewport v)
    {
        int I(Viewport.RenderInfoType t, Viewport.RenderInfo i) => v.GetRenderInfo(t, i);
        return (I(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.PrimitivesInFrame), I(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame), I(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.PrimitivesInFrame), I(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.DrawCallsInFrame));
    }
    public static async Task Print(Node root)
    {
        var tree = root.GetTree(); var view = root.GetViewport(); async Task Wait() { for (int i = 0; i < 3; i++) await root.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
        await Wait(); var all = Now(view); GD.Print($"PART all: camera {all.tri} triangles {all.calls} calls, shadows {all.shTri} triangles {all.shCalls} calls");
        var parts = new List<Node3D>(); void Take(Node n) { foreach (var c in n.GetChildren()) if (c is Stage) Take(c); else if (c is Node3D d and not Camera3D && d.Visible) parts.Add(d); } Take(root);
        foreach (var p in parts) { p.Visible = false; await Wait(); var a = Now(view); p.Visible = true; if (all.tri + all.shTri != a.tri + a.shTri) GD.Print($"PART {(p.GetType().Name)}: camera {all.tri - a.tri} triangles {all.calls - a.calls} calls, shadows {all.shTri - a.shTri} triangles {all.shCalls - a.shCalls} calls"); }
    }
}
