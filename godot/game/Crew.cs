using System;
using System.Threading;
using Godot;

namespace Deepmaw;

/// <summary>
/// Work beside the picture that makes things of the engine (meshes) must be over before the engine is: whoever quits while a house falls ended now and then with a crash, because a mesh
/// was still being made while the engine was taken down. Such work goes through Of; when the program ends, nothing new begins and what runs is waited for.
/// </summary>
public static partial class Crew
{
    static int at, asked; static volatile bool over;
    sealed partial class End : Node { public override void _ExitTree() => Rest(); }

    /// <summary>The same work, done only while the program lives. Call it from the main thread.</summary>
    public static Action Of(Action work)
    {
        if (asked == 0 && Engine.GetMainLoop() is SceneTree t) { asked = 1; t.Root.CallDeferred(Node.MethodName.AddChild, new End { Name = "CrewEnd" }); }
        return () => { Interlocked.Increment(ref at); try { if (!over) work(); } finally { Interlocked.Decrement(ref at); } };
    }
    /// <summary>At the very end: at most two seconds. The engine must go on taking orders meanwhile, or a worker that waits for an answer of it would wait for ever.</summary>
    static void Rest()
    {
        over = true; ulong from = Time.GetTicksMsec(); while (Volatile.Read(ref at) > 0 && Time.GetTicksMsec() - from < 2000) { RenderingServer.ForceSync(); Thread.Sleep(1); }
        if (Volatile.Read(ref at) > 0) GD.Print("The work beside the picture did not end in two seconds.");
    }
}
