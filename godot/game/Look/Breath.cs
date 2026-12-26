using System;

namespace Deepmaw;

/// <summary>Small collections in time instead of a large one now and then. Left alone, .NET waits until as much has been thrown away as the processor's cache suggests (here a quarter of a gigabyte), and as the builders of houses fill
/// tens of megabytes that are still in use, the picture then stood still for 50 to 65 ms. Every few megabytes it is 2 to 6 ms. Called once a picture while somebody plays, not while a match loads. --breath=0 leaves it out, another number is megabytes.</summary>
public static class Breath
{
    static long last; static readonly long every = (long)(Main.ArgF("breath", 8) * 1048576); static int seen; public static int Taken { get; private set; }
    public static void Step()
    {
        if (every <= 0) return; long now = GC.GetTotalAllocatedBytes(false); int n = GC.CollectionCount(0); if (n != seen) { seen = n; last = now; return; } /* .NET has just done it by itself */
        if (now - last < every) return; GC.Collect(0, GCCollectionMode.Forced, true); Taken++; seen = GC.CollectionCount(0); last = now;
    }
}
