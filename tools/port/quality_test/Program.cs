// Rules of the graphics levels against made-up graphics cards: dotnet run --project tools/port/quality_test
using System;
using Deepmaw;

int bad = 0; void Check(string what, bool ok, object x = null) { if (!ok) bad++; Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {what} {x}"); }
// a card: fixed ms + ms for the whole picture at scale 1. Returns share of time over 16.7 ms in the last half, changes, last scale
(float over, int changes, float scale, float stuck) Play(ResolutionGovernor g, Func<float, (float fix, float full, float busy)> card, float secs, bool tells = true)
{
    float t = 0; int slow = 0, n = 0, c0 = g.Changes;
    while (t < secs) { var (fix, full, busy) = card(t); float gpu = fix + full * g.Scale * g.Scale, frame = MathF.Ceiling(Math.Max(gpu, busy) / 16.667f) * 16.667f; g.Tick(frame / 1000, tells ? gpu : 0, frame, busy); t += frame / 1000; if (t > secs / 2) { n++; if (gpu > 16.7f) slow++; } }
    return ((float)slow / n, g.Changes - c0, g.Scale, g.Stuck);
}
ResolutionGovernor G(float a, float b) { var g = new ResolutionGovernor(); g.Range(a, b); return g; }

var r = Play(G(0.5f, 1), _ => (2, 6, 5), 60); Check("a strong card keeps every pixel", r.scale == 1 && r.changes == 0, r);
r = Play(G(0.5f, 1), _ => (3, 24, 5), 60); Check("a weaker one gets a smaller picture and holds 60", r.over < 0.03f && r.scale is < 0.8f and > 0.5f && r.changes <= 4, r);
r = Play(G(0.5f, 1), t => (3, 14 + 1.2f * MathF.Sin(t * 9), 5), 300); Check("no going to and fro at the edge", r.changes <= 8 && r.over < 0.05f, r);
r = Play(G(0.5f, 1), t => (3, t is > 20 and < 40 ? 30 : 9, 5), 90); Check("a fight in smoke: down, and up again afterwards", r.scale == 1 && r.changes is >= 2 and <= 8, r);
r = Play(G(0.57f, 0.85f), _ => (2, 80, 5), 30); Check("never below the level's smallest picture, and it says so", r.scale == 0.57f && r.stuck > 10, r);
r = Play(G(0.5f, 1), _ => (2, 6, 34), 60); Check("a slow processor costs no pixels", r.scale == 1 && r.changes == 0, r);
r = Play(G(0.5f, 1), _ => (2, 6, 34), 60, false); Check("the same when the card does not tell its time", r.scale == 1 && r.changes == 0, r);
r = Play(G(0.5f, 1), _ => (3, 40, 5), 60, false); Check("without the card's time a slow picture still gets smaller", r.scale < 0.75f, r);
{ var g = G(0.5f, 1); int c = 0; float t = 0; while (t < 1.2f) { if (g.Tick(0.05f, 40, 50, 5)) c++; t += 0.05f; } var one = g.Scale; g.Tick(0.1f, 40, 900, 5); Check("reacts within about a second; a loading pause does not count", one < 1 && c == 1 && g.Scale == one, (one, c)); }

(int level, int tries) Pick(float low, float medium, float high, float ultra) { var p = new QualityPicker(); int n = 0; var ms = new[] { low, medium, high, ultra }; while (!p.Done && n < 9) { p.Result(ms[p.Level]); n++; } return (p.Level, n); }
var q = Pick(1, 2, 4, 7); Check("strong card: Ultra in two tries", q == (3, 2), q); q = Pick(2, 4, 8, 15); Check("a GTX 1660 of this kind: High", q == (2, 2), q); q = Pick(4, 8, 14, 30); Check("a laptop: Medium", q == (1, 2), q); q = Pick(12, 25, 50, 90); Check("an old one: Low, and it ends", q == (0, 3), q);
// what fits into the memory is a limit, however fast the card is
int Capped(double gb, bool shared, bool packed, double card = 0) { var p = new QualityPicker(); int most = QualityPicker.Fits(gb, shared, packed, card), high = 0, n = 0; p.Limit(most); while (!p.Done && n++ < 9) { high = Math.Max(high, p.Level); p.Result(1); } if (high > most) Check("never tries what does not fit", false, (gb, shared, packed, high)); return p.Level; }
Check("a fast Mac with 8 GB: Medium", Capped(8, true, true) == 1); Check("a fast Mac with 16 GB: Ultra", Capped(16, true, true) == 3); Check("8 GB without packed pictures: Low", Capped(8, true, false) == 0); Check("16 GB without packed pictures: Medium", Capped(16, true, false) == 1); Check("a fast card in a PC with 8 GB: Medium", Capped(7.9, false, true, 8) == 1); Check("12 GB: Medium, shared or not", Capped(11.7, true, true) == 1 && Capped(11.7, false, true) == 1); Check("a PC sold with 16 GB that reports 15.4: not limited", Capped(15.4, false, true, 8) == 3); Check("4 GB: Low", Capped(3.9, false, true) == 0);
Check("a card with 2 GB: Medium, with 1 GB: Low, with 4 GB: not limited", Capped(32, false, true, 2) == 1 && Capped(32, false, true, 1) == 0 && Capped(32, false, true, 3.99) == 3); Check("the card's size does not count when it has none of its own", Capped(16, true, true, 0.5) == 3);
Check("the honest line: only for High and Ultra, only where it is true", QualityPicker.Small(1, 8, false, 1) == "" && QualityPicker.Small(2, 16, false, 8) == "" && QualityPicker.Small(2, 0, false, 0) == "" && QualityPicker.Small(2, 8, false, 8).Contains("8 GB") && QualityPicker.Small(3, 32, false, 2).Contains("card"), QualityPicker.Small(2, 11.7, false, 0) + " |" + QualityPicker.Small(3, 32, false, 2)); Check("memory unknown: not limited", Capped(0, true, true) == 3);
{ var p = new QualityPicker(); p.Limit(1); p.Result(99); p.Result(99); Check("8 GB and slow: Low", p.Done && p.Level == 0); }
{ var p = new QualityPicker(); p.Weak(); Check("no card: Low at once", p.Done && p.Level == 0); }
Console.WriteLine(bad == 0 ? "QUALITY PASS" : $"QUALITY FAIL {bad}"); return bad == 0 ? 0 : 1;
