using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core.Modes; using Making; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;
/// <summary>What the maker's line says back while something is typed (core/Modes/Maker/Typed.cs).</summary>
static class TypedChecks
{
    static string Marked(string s) => string.Join(' ', Typed.Parts(s, Maker.Meant(s)).Where(p => !p.Known).Select(p => p.Word));
    static void Ok(bool ok, string name, string info = "") => Check(name, ok, info);
    public static void Run()
    {
        foreach (var (s, lost) in new[] { ("piano", ""), ("a horse with a pink wimple", "pink wimple"), ("zebra with laser eyes", "laser eyes"), ("quantum toaster", "quantum"), ("a wombat", "wombat"), ("xyzzyq", "xyzzyq"), ("car that glorfs", "glorfs"), ("gitar", ""), ("a cat on a piano", "") }) Ok(Marked(s) == lost, $"marked in \"{s}\": \"{lost}\"", Marked(s));
        foreach (var (s, meant) in new[] { ("piano", ""), ("a cat on a piano", ""), ("quantum toaster", "A toaster, without \u201cquantum\u201d"), ("gitar", "A guitar"), ("a wombat", "Nearest to a wombat: a capybara."), ("unicorn with laser eyes", "A unicorn, without \u201claser eyes\u201d"), ("quantum umbrella", "An umbrella, without \u201cquantum\u201d"), ("pia", "Nearest to a pia: flowers in a pot.") }) { string q = Typed.Meant(s, Maker.Meant(s)); Ok(q == meant, $"said of \"{s}\"", q); }
        List<string> Of(string s) => Typed.Offers(s, Maker.Meant(s)); foreach (string s in new[] { "pia", "win", "a red pia", "piano", "car", "quantum car", "sleeping bear", "two old red wooden bo", "gitar", "horse " }) Console.WriteLine($"  {s} -> {string.Join(" | ", Of(s).Select(o => Typed.Tail(s, o)))}");
        Ok(Of("pia").Contains("piano") && Of("a red pia").Contains("a red piano") && Of("win").Contains("winged"), "the word being typed is offered, a thing or how it is"); Ok(Typed.Tail("a red pia", "a red piano") == "piano" && Typed.Tail("piano", "piano with wings") == "\u2026 with wings", "only what is new is shown");
        string bad = ""; int n = 0; foreach (string s in new[] { "piano", "car", "cow", "ladder", "boulder", "bear", "tree", "boat", "chair", "house", "cat", "umbrella", "robot", "shark", "pizza", "dragon", "balloon", "horse", "bed", "drum" }) foreach (string o in Of(s)) { n++; var f = Maker.Meant(o); if (!f.Sure || Typed.Lost(f).Count > 0) bad += $"{o} ({f.Note}); "; } Ok(bad == "" && n >= 40, $"every one of {n} offers is understood", bad);
        var b = new LetterBoard(); var seen = new HashSet<string>(); for (int y = 0; y < 4; y++) { for (int x = 0; x < 10; x++) { seen.Add(b.Key); b.Move(1, 0); } b.Move(0, 1); } Ok(seen.Count == 30, "the stick reaches every key of the board", $"{seen.Count}"); b.Home(); b.Move(0, 1); b.Move(0, -1); Ok(b.Key == "g" || b.Key == "f" || b.Key == "h", "down and up again is where it was", b.Key);
    }
}
