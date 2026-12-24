using System.Diagnostics;
using System.Threading;
using Godot;

namespace Deepmaw;

/// <summary>
/// Ends the program for certain. Godot 4.8 sometimes never comes back from its own clean-up: every thread sleeps, the window is gone, the process stays (measured on the cloud machine; the cause lies
/// in the engine and is not known; the more there is on the stage, the more often). Save first, then call Now: if the engine has not ended after three seconds, the process ends itself.
/// </summary>
public static class QuitGuard
{
    public static void Now(SceneTree tree, int code = 0)
    {
        Safety.Clear(); new Thread(() => { Thread.Sleep(3000); Process.GetCurrentProcess().Kill(); }) { IsBackground = true, Name = "QuitGuard" }.Start(); tree.Quit(code);
    }
}
