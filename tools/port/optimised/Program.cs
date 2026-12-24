// Were our own libraries in a packed game built with optimisation? dotnet run --project tools/port/optimised <folder>   Exit code 1 if one was not.
using System; using System.IO; using System.Reflection.Metadata; using System.Reflection.PortableExecutable;
int bad = 0, seen = 0;
foreach (var file in Directory.GetFiles(args[0], "*.dll", SearchOption.AllDirectories))
{
    if (!Path.GetFileName(file).StartsWith("deepmaw", StringComparison.OrdinalIgnoreCase)) continue; seen++;
    using var pe = new PEReader(File.OpenRead(file)); var m = pe.GetMetadataReader(); int modes = -1;
    foreach (var h in m.GetAssemblyDefinition().GetCustomAttributes())
    {
        var a = m.GetCustomAttribute(h); if (a.Constructor.Kind != HandleKind.MemberReference) continue; var t = m.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent; if (t.Kind != HandleKind.TypeReference || m.GetString(m.GetTypeReference((TypeReferenceHandle)t).Name) != "DebuggableAttribute") continue;
        var b = m.GetBlobReader(a.Value); b.ReadUInt16(); modes = b.ReadInt32();
    }
    bool slow = (modes & 256) != 0 && modes != -1; if (slow) bad++; Console.WriteLine($"{(slow ? "NOT OPTIMISED" : "optimised")}  {Path.GetFileName(file)}  (flags {modes})");
}
if (seen == 0) { Console.WriteLine("no library of ours found"); return 1; }
return bad == 0 ? 0 : 1;
