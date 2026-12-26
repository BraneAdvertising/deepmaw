using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Net; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;
/// <summary>The short code for joining (core/Net/JoinCode.cs): there and back, slips are told, addresses stay addresses.</summary>
static class CodeChecks
{
    public static void Run()
    {
        const int own = 47623; var r = new Random(4); int back = 0, slips = 0, told = 0, swaps = 0, seen = 0, wrongPlace = 0; for (int i = 0; i < 4000; i++)
        {
            string a = i == 0 ? "0.0.0.0" : i == 1 ? "255.255.255.255" : $"{r.Next(256)}.{r.Next(256)}.{r.Next(256)}.{r.Next(256)}"; int port = i % 2 == 0 ? own : r.Next(1, 65536); string c = JoinCode.Of(a, port, own); if (JoinCode.Read(i % 3 == 0 ? c.ToLowerInvariant().Replace("-", " ") : c, own, out string b, out int p, out _) && a == b && p == port) back++;
            var q = c.Replace("-", "").ToCharArray(); int at = r.Next(q.Length); char had = q[at]; foreach (char s in JoinCode.Signs) if (s != had) { q[at] = s; slips++; if (!JoinCode.Read(new string(q), own, out _, out _, out string why) && why.Length > 0) told++; } q[at] = had;
            int k = r.Next(q.Length - 1); if (q[k] != q[k + 1]) { (q[k], q[k + 1]) = (q[k + 1], q[k]); swaps++; if (!JoinCode.Read(new string(q), own, out _, out _, out _)) seen++; }
        }
        Check("code: 4000 addresses there and back, small letters and gaps too", back == 4000, $"{back}, one is {JoinCode.Of("203.0.113.7", own, own)}, with a port {JoinCode.Of("203.0.113.7", 5000, own)}"); Check("code: every single wrong letter is told", told == slips, $"{told} of {slips}"); Check("code: two letters in the wrong order are nearly always told", seen > 0.93f * swaps, $"{seen} of {swaps}");
        Check("code: what looks alike is not in it", !JoinCode.Signs.Any(c => "0O1IL2Z5S8BV".Contains(c)) && JoinCode.Signs.Distinct().Count() == 24, JoinCode.Signs); Check("code: an address stays an address", !JoinCode.Looks("192.168.1.20") && !JoinCode.Looks("friend.example:5000") && !JoinCode.Looks("localhost") && JoinCode.Looks("ACDE-FGHJ") && wrongPlace == 0, "");
        string W(string t) { JoinCode.Read(t, own, out _, out _, out string w); return w; } Check("code: it says what is wrong", W("ACDE-FG0J").Contains("no \u201c0\u201d") && W("ACDE-FG").Contains("has 6") && W("") != "" && JoinCode.Of("no address", own, own) == "", $"{W("ACDE-FG0J")} / {W("ACDE-FG")}");
    }
}
