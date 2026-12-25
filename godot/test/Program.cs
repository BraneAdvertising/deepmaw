// Checks of the rules without the engine: `dotnet run --project godot/test`. Prints PASS or FAIL for each; the exit code is the number of failures.
// Add yours in a file of your own beside this one: a static class with a name ending in "Checks" and `public static void Run()`. It is found by itself; nobody needs to touch this file. One name as an argument runs only that class.
using System; using System.Linq; using System.Reflection; using Deepmaw.Tests;
if (args.Length > 0 && args[0] == "mouth") { MouthTable.Print(); return 0; }
if (args.Length > 0 && args[0] == "hides") { HideMaker.Write(); return 0; }
if (args.Length > 0 && args[0] == "teeth") { GripTable.Teeth(); return 0; }
if (args.Contains("old")) { GripTable.Old = true; args = args.Where(x => x != "old").ToArray(); }
if (args.Length > 0 && args[0] == "lie") { LieTell.Print(); return 0; }
if (args.Length > 0 && args[0] == "behind") { BehindTable.Print(); return 0; }
if (args.Length > 0 && args[0] == "reach") { TailChecks.Print(); return 0; }
if (args.Length > 0 && args[0] == "blows") { BlowChecks.Print(); return 0; }
if (args.Length > 0 && args[0] == "grip") { GripTable.Print(args.Length > 1 ? args.Skip(1).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray() : new[] { 0.6f, 1, 1.3f }); return 0; }
var all = Assembly.GetExecutingAssembly().GetTypes().Where(t => t.Name.EndsWith("Checks") && (args.Length == 0 || t.Name.StartsWith(args[0], StringComparison.OrdinalIgnoreCase))).OrderBy(t => t.Name, StringComparer.Ordinal).ToArray();
if (all.Length == 0) { Console.WriteLine("FAIL  no checks found"); return 1; }
foreach (var t in all)
{
    var run = t.GetMethod("Run", BindingFlags.Public | BindingFlags.Static); if (run == null) { T.Check(t.Name, false, "has no public static Run()"); continue; }
    try { run.CreateDelegate<Action>()(); } catch (Exception e) { T.Check(t.Name + " threw", false, e.ToString()); }
}
Console.WriteLine($"{T.Good} passed, {T.Bad} failed"); return T.Bad;
