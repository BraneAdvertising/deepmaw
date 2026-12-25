using System; using System.Globalization;
namespace Deepmaw.Core.Play;

/// <summary>
/// How far it is, for the signs. The bodies of space are far smaller and nearer here than in truth, so a distance is told with the measure of the place where the goal lies: on the Earth as it is, in the solar system so that
/// the ring of the Earth is 1 AU, in the cosmos so that it is billions of light years wide. One fixed factor for each place: it falls evenly on the way and to nothing on arrival. (It went through the curve by which the heights of
/// bodies are told, Ladder.Height: there 1.7 times as far was 3.2 times as much.)
/// </summary>
public static class Telling
{
    const double AU = 1.495978707e11, LY = 9.4607e15;
    /// <summary>True metres for one metre of the world, for a goal that lies there.</summary>
    public static double Measure(World w, float x, float z)
    {
        if (w.Isles?.Skies is not { Out: true } s) return 1; double dx = x - s.TopX, dz = z - s.TopZ; return Math.Sqrt(dx * dx + dz * dz) < 1.1 * Skies.Reach4 ? AU / (Skies.EarthRing * (double)Skies.U4) : 3.9e25 / Skies.Reach5;
    }
    /// <summary>From skin to skin, in metres as they are told. size: radius of the goal; up: how much higher it lies, counted only in space, where one goes up and down as well.</summary>
    public static double Away(World w, float x, float z, float r, float toX, float toZ, float up = 0, float size = 0)
    {
        double dx = toX - (double)x, dz = toZ - (double)z, dy = w.Isles?.Skies is { Out: true } ? up : 0; return Math.Max(0, Math.Sqrt(dx * dx + dy * dy + dz * dz) - r - size) * Measure(w, toX, toZ);
    }
    static string N(double v) => v < 10 ? v.ToString("0.0", CultureInfo.InvariantCulture) : Math.Round(v).ToString("N0", CultureInfo.InvariantCulture);
    /// <summary>A length up to the edge of the universe.</summary>
    public static string Far(double h, bool imperial)
    {
        if (imperial && h < 0.3 * AU) return h < 1e9 ? N(h / 1609.344) + " mi" : N(h / 1609.344e6) + " million mi";
        return h < 1e9 ? N(h / 1000) + " km" : h < 0.3 * AU ? N(h / 1e9) + " million km" : h < 0.1 * LY ? (h < 10 * AU ? (h / AU).ToString("0.00", CultureInfo.InvariantCulture) : N(h / AU)) + " AU" : h < 1e6 * LY ? N(h / LY) + " light years" : h < 1e9 * LY ? N(h / LY / 1e6) + " million light years" : h < 8e25 ? N(h / LY / 1e9) + " billion light years" : "the universe";
    }
    /// <summary>A length one can walk.</summary>
    public static string Near(double m, bool imperial)
    {
        var c = CultureInfo.InvariantCulture; if (imperial) { double ft = m * 3.28084; return ft < 1 ? (ft * 12).ToString("0", c) + " in" : ft < 10 ? ft.ToString("0.0", c) + " ft" : ft < 5280 ? ft.ToString("0", c) + " ft" : (ft / 5280).ToString("0.0", c) + " mi"; }
        return m < 0.995 ? (m * 100).ToString("0", c) + " cm" : m < 10 ? m.ToString("0.0", c) + " m" : m < 1000 ? m.ToString("0", c) + " m" : (m / 1000).ToString("0.0", c) + " km";
    }
    /// <summary>A distance in words.</summary>
    /// <summary>Empty where they touch: "0 cm" stood between two bodies as large as planets.</summary>
    public static string Distance(double told, bool imperial) => told <= 0 ? "" : told < 1e6 ? Near(told, imperial) : Far(told, imperial);
}
