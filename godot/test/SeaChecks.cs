using System; using System.Diagnostics; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The open sea and its surf.</summary>
static class SeaChecks
{
  public static void Run()
  {
    { var isle = new Island(7, 560); var sea = new Sea(isle); float lo = 9, hi = -9; bool fin = true; for (int i = 0; i < 20000; i++) { float a = i * 0.37f, off = (i % 400) * 0.5f, d = isle.CoastAt(a) + off, y = sea.Height(MathF.Cos(a) * d, MathF.Sin(a) * d, i * 0.05f); fin &= float.IsFinite(y); lo = MathF.Min(lo, y); hi = MathF.Max(hi, y); } Check("the sea stays within reason", fin && lo > -2 && hi < 2.5f && hi > 0.6f, $"{lo:F2} to {hi:F2} m"); }
    { var isle = new Island(7, 560); var sea = new Sea(isle); const float th = 1; float Top(float off) { float c = isle.CoastAt(th), best = -9, at = 0; for (float t = 0; t < Sea.Period; t += 0.05f) { float y = sea.Height(MathF.Cos(th) * (c + off), MathF.Sin(th) * (c + off), 100 + t); if (y > best) { best = y; at = t; } } return at; } float far = Top(20), near = Top(14), lag = ((near - far) % Sea.Period + Sea.Period) % Sea.Period; Check("breakers come towards the beach", lag > 0.2f && lag < 2.5f, $"6 m in {lag:F2} s"); }
    { var isle = new Island(7, 560); var sea = new Sea(isle); long a = GC.GetAllocatedBytesForCurrentThread(); var t = Stopwatch.StartNew(); float q = 0; for (int i = 0; i < 100000; i++) q += sea.Height(600 + i % 300, 200, i * 0.01f); double us = t.Elapsed.TotalMilliseconds * 1000 / 100000; a = GC.GetAllocatedBytesForCurrentThread() - a; Check("asking the sea for its height makes no garbage", a < 1000 && float.IsFinite(q), $"{us:F2} us each"); }
    { var isle = new Island(7, 560); var sea = new Sea(isle); float Rough() { double q = 0; int n = 0; for (int i = 0; i < 4000; i++) { float y = sea.Height(900 + i % 400, 300 + i / 10, i * 0.13f); q += y * y; n++; } return 4 * MathF.Sqrt((float)(q / n)); } float a = Rough(); sea.Gale = 1; float b = Rough(); sea.Gale = 0; float c = Rough(); Check("a storm raises the sea and it settles again", b > 1.8f * a && b < 8 && c == a, $"height of the higher waves {a:F2} m, storm {b:F2} m"); }
    { float G(Weather x) => new World(new MatchSetup { Seed = 7, Weather = x }).Sea.Gale; Check("the weather of the match moves the sea", G(Weather.Clear) == 0 && G(Weather.Mist) == 0 && G(Weather.Rain) > 0.1f && G(Weather.Storm) == 1, ""); }
  }
}
