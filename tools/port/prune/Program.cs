// Takes out of a package what can never be loaded: dotnet run --project tools/port/prune <folder> ...
// Kept: our libraries, Godot's, and every library that can be reached from them reference by reference. Out: the rest of .NET (XML, databases, web servers, Visual Basic ...) and the debugger's files. The list the program starts by (*.deps.json) is
// shortened with them, or it would refuse to start. A library that is only named in a text would be missed: we do not do that; the self-test of packed.sh would show it.
using System.Reflection.Metadata; using System.Reflection.PortableExecutable; using System.Text.Json.Nodes;
string[] roots = { "DEEPMAW", "Deepmaw.Core", "GodotSharp", "GodotPlugins", "System.Private.CoreLib", "System.Runtime" }, debug = { "mscordaccore", "mscordbi", "Microsoft.DiaSymReader", "clrgcexp", "libmscordaccore", "libmscordbi", "libclrgcexp", "createdump", "clretwrc" };
foreach (var data in args.SelectMany(a => Directory.GetDirectories(a, "data_*")))
{
    var have = Directory.GetFiles(data).Where(f => f.EndsWith(".dll") && Managed(f)).ToDictionary(f => Path.GetFileNameWithoutExtension(f)); var seen = new HashSet<string>(); var todo = new Queue<string>(roots.Where(have.ContainsKey)); if (!have.ContainsKey("DEEPMAW")) { Console.WriteLine($"FAIL prune: no DEEPMAW.dll in {data}"); return 1; }
    while (todo.Count > 0) { var n = todo.Dequeue(); if (!seen.Add(n)) continue; using var p = new PEReader(File.OpenRead(have[n])); var m = p.GetMetadataReader(); foreach (var h in m.AssemblyReferences) { var r = m.GetString(m.GetAssemblyReference(h).Name); if (have.ContainsKey(r)) todo.Enqueue(r); } }
    var gone = have.Where(q => !seen.Contains(q.Key)).Select(q => q.Value).Concat(Directory.GetFiles(data).Where(f => debug.Any(d => Path.GetFileName(f).StartsWith(d)))).Distinct().ToList(); long size = gone.Sum(f => new FileInfo(f).Length); var names = gone.Select(f => Path.GetFileName(f)!).ToHashSet();
    var list = Path.Combine(data, "DEEPMAW.deps.json"); var j = JsonNode.Parse(File.ReadAllText(list))!; int cut = 0; foreach (var target in j["targets"]!.AsObject()) foreach (var lib in target.Value!.AsObject()) foreach (var kind in new[] { "runtime", "native" }) if (lib.Value![kind] is JsonObject o) foreach (var k in o.Select(q => q.Key).ToList()) if (names.Contains(Path.GetFileName(k))) { o.Remove(k); cut++; }
    File.WriteAllText(list, j.ToJsonString(new() { WriteIndented = true })); foreach (var f in gone) File.Delete(f); Console.WriteLine($"{Path.GetFileName(data)}: {gone.Count} files less, {size / 1e6:F0} MB; {cut} lines of the list");
}
return 0;
static bool Managed(string f) { try { using var p = new PEReader(File.OpenRead(f)); return p.HasMetadata; } catch (BadImageFormatException) { return false; } }
