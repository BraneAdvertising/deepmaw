using System;

namespace Making;

/// <summary>Long work asks here now and then whether anybody still wants it. Whoever starts it on a thread of his own says how to tell (When) and catches the exception; without that nothing ever stops.</summary>
public static class Quit
{
    [ThreadStatic] static Func<bool> when;
    public static void Check() { if (when != null && when()) throw new OperationCanceledException(); }
    /// <summary>Does the work as long as it is wanted. False: it was stopped.</summary>
    public static bool Unless(Func<bool> stale, Action work) { var was = when; when = stale; try { Check(); work(); return true; } catch (OperationCanceledException) { return false; } finally { when = was; } }
}
