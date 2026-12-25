using System;
using System.Threading.Tasks;
using Making;

namespace Deepmaw;

/// <summary>A thing that was asked for and builds itself while one looks: a worker makes it and packs the coarse level first, the full one after that; the picture never waits. Poll it once a picture, then give Goods and Since to Medley.Put.</summary>
public sealed class Order
{
    volatile Thing thing; volatile Packed coarse, full; volatile Exception broke; double born = -1; readonly long asked = System.Diagnostics.Stopwatch.GetTimestamp();
    /// <summary>null until the coarse one is there.</summary>
    public Depot.Goods Goods { get; private set; } public Thing Thing => thing; public Exception Broke => broke; public bool Full { get; private set; } /// <summary>Milliseconds from the wish until it stood there coarse, and until it was complete.</summary>
    public double Coarse { get; private set; } public double Complete { get; private set; }
    public Order(Func<Thing> make, float age) => Task.Run(() => { try { var t = make(); coarse = Packed.Of(t, age, 2, 2); thing = t; full = Packed.Of(t, age); } catch (Exception e) { broke = e; } });
    /// <summary>now: seconds of the picture's clock. True: it can be drawn.</summary>
    public bool Poll(double now)
    {
        if (!Full && full is { } f) { var g = Depot.Add(f, thing?.Name); if (g != null) { Depot.Drop(Goods); Goods = g; Full = true; Complete = System.Diagnostics.Stopwatch.GetElapsedTime(asked).TotalMilliseconds; if (Coarse == 0) Coarse = Complete; } coarse = null; full = null; } else if (Goods == null && coarse is { } c) { Goods = Depot.Add(c); Coarse = System.Diagnostics.Stopwatch.GetElapsedTime(asked).TotalMilliseconds; coarse = null; } if (Goods != null && born < 0) born = now; if (Goods != null) Depot.Send(2); return Goods != null;
    }
    /// <summary>How long it has been building itself; from 2 seconds on it stands.</summary>
    public float Since(double now) => born < 0 ? 0 : MathF.Min(9, (float)(now - born)); public void Drop() { Depot.Drop(Goods); Goods = null; }
}
