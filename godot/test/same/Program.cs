using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Deepmaw.Net;

// Every PC must work out the same world and the same match, bit for bit.
int bad = 0; void Ok(bool c, string t, string v = "") { if (!c) bad++; Console.WriteLine((c ? "PASS  " : "FAIL  ") + t + (v == "" ? "" : "  " + v)); }
var asm = typeof(SameWorld).Assembly; var own = asm.GetType("Deepmaw.Core.MathF"); var sys = typeof(MathF);

// 1. our own sine and the like: how near to the system's, how fast
var r = new Random(3); foreach (var (name, lo, hi) in new[] { ("Sin", -2000f, 2000f), ("Cos", -2000f, 2000f), ("Tan", -1.5f, 1.5f), ("Exp", -40f, 40f), ("Log", 1e-6f, 1e6f), ("Log2", 1e-6f, 1e6f), ("Log10", 1e-6f, 1e6f), ("Atan", -50f, 50f), ("Asin", -1f, 1f), ("Acos", -1f, 1f), ("Tanh", -9f, 9f), ("Cbrt", -1e6f, 1e6f) })
{
    var a = own.GetMethod(name, new[] { typeof(float) }).CreateDelegate<Func<float, float>>(); var b = typeof(Math).GetMethod(name, new[] { typeof(double) }).CreateDelegate<Func<double, double>>(); double worst = 0; for (int i = 0; i < 200000; i++) { float x = lo + (hi - lo) * r.NextSingle(); double want = b(x), e = Math.Abs(a(x) - want) / Math.Max(name is "Sin" or "Cos" ? 1 : 1e-6, Math.Abs(want)); worst = Math.Max(worst, e); }
    Ok(worst < 2e-7, name + " is right", $"off by {worst:0.0e+0} at most");
}
{
    var a = own.GetMethod("Atan2").CreateDelegate<Func<float, float, float>>(); double worst = 0; for (int i = 0; i < 400000; i++) { float y = r.NextSingle() * 200 - 100, x = r.NextSingle() * 200 - 100; if (i % 10 == 0) y = 0; if (i % 15 == 0) x = 0; if (i % 7 == 0) y = -y; worst = Math.Max(worst, Math.Abs(a(y, x) - Math.Atan2(y, x))); } Ok(worst < 4e-7, "Atan2 is right", $"off by {worst:0.0e+0} at most");
    var p = own.GetMethod("Pow").CreateDelegate<Func<float, float, float>>(); worst = 0; for (int i = 0; i < 400000; i++) { float x = r.NextSingle() * 300, y = r.NextSingle() * 8 - 4; double want = Math.Pow(x, y); if (want is < 1e-30 or > 1e30) continue; worst = Math.Max(worst, Math.Abs(p(x, y) - want) / want); } bool odd = new[] { (-2f, 3f), (-2f, 2f), (0f, 2f), (0f, -1f), (-8f, 0.5f), (5f, 0f), (0f, 0f), (1f, 9f), (-1f, 1001f) }.All(q => p(q.Item1, q.Item2).Equals(MathF.Pow(q.Item1, q.Item2))); Ok(worst < 2e-7 && odd, "Pow is right, at 0 and below as well", $"off by {worst:0.0e+0} at most");
}
{
    var xs = Enumerable.Range(0, 4096).Select(i => r.NextSingle() * 100).ToArray(); string v = ""; foreach (string n in new[] { "Sin", "Exp", "Log" }) { var a = own.GetMethod(n, new[] { typeof(float) }).CreateDelegate<Func<float, float>>(); var b = sys.GetMethod(n, new[] { typeof(float) }).CreateDelegate<Func<float, float>>(); double T(Func<float, float> f) { double best = 1e9; float sum = 0; for (int k = 0; k < 40; k++) { long t = Stopwatch.GetTimestamp(); foreach (float x in xs) sum += f(x); best = Math.Min(best, Stopwatch.GetElapsedTime(t).TotalNanoseconds / xs.Length); } GC.KeepAlive(sum); return best; } v += $"{n} {T(a):0.0} ns, the system's {T(b):0.0}   "; } Console.WriteLine("      " + v);
}

// 2. nothing in core asks the system again
{
    using var s = File.OpenRead(asm.Location); using var pe = new PEReader(s); var m = pe.GetMetadataReader(); var found = new List<string>(); string[] no = { "Sin", "Cos", "Tan", "SinCos", "SinPi", "CosPi", "Asin", "Acos", "Atan", "Atan2", "Sinh", "Cosh", "Tanh", "Exp", "Exp2", "ExpM1", "Log", "Log2", "Log10", "Pow", "Cbrt", "Hypot", "FusedMultiplyAdd", "ReciprocalEstimate", "ReciprocalSqrtEstimate", "MultiplyAddEstimate" };
    foreach (var h in m.MemberReferences) { var q = m.GetMemberReference(h); if (q.Parent.Kind != HandleKind.TypeReference) continue; var t = m.GetTypeReference((TypeReferenceHandle)q.Parent); string type = m.GetString(t.Name), space = m.GetString(t.Namespace), name = m.GetString(q.Name); if (space == "System" && type is "MathF" or "Math" or "Single" or "Double" && no.Contains(name)) found.Add(type + "." + name); if (space.StartsWith("System.Runtime.Intrinsics")) found.Add(space + "." + type); }
    Ok(found.Count == 0, "core asks no system for a sine, a power or a fused multiply", string.Join(" ", found.Distinct()));
}

// 2b. what a guest works out for itself does not ask the vectors of .NET for more than + and - either: their turns take the system's sine, and some of them add and multiply in one step where the processor can (another last bit on a Mac or an old PC)
{
    /* these are only asked on the host, or for the picture: poses of bodies, camera of the scenes, what a limb touches, how a thing is packed */ string[] free = { "Deepmaw.Core.Body.", "Deepmaw.Core.Motion.", "Deepmaw.Core.Tumble." /* splinters in the picture */, "Deepmaw.Core.Story.Places", "Deepmaw.Core.Story.Scene", "Deepmaw.Core.Blocks." /* pictures */ }, methods = { "Deepmaw.Core.Breaking.Press", "Deepmaw.Core.Crowd.Tread" }, exact = { "get_Zero", "get_One", "get_UnitX", "get_UnitY", "get_UnitZ", "get_Identity", ".ctor", "op_Addition", "op_Subtraction", "op_Multiply", "op_Division", "op_UnaryNegation", "op_Equality", "op_Inequality", "Min", "Max", "Abs", "Cross", "get_Item", "set_Item", "Add", "Subtract", "Negate", "LessThan", "get_Count", "op_Implicit" };
    using var s = File.OpenRead(asm.Location); using var pe = new PEReader(s); var m = pe.GetMetadataReader(); var risky = new Dictionary<int, string>(); for (int i = 1; i <= m.MemberReferences.Count; i++) { var q = m.GetMemberReference(MetadataTokens.MemberReferenceHandle(i)); if (q.Parent.Kind != HandleKind.TypeReference) continue; var t = m.GetTypeReference((TypeReferenceHandle)q.Parent); string type = m.GetString(t.Name), name = m.GetString(q.Name); if (m.GetString(t.Namespace) == "System.Numerics" && (type is "Vector2" or "Vector3" or "Vector4" ? !exact.Contains(name) : type is "Quaternion" or "Matrix4x4" or "Matrix3x2" or "Plane" && name is not (".ctor" or "get_Identity"))) risky[0x0A000000 | i] = type + "." + name; }
    var bad2 = new SortedSet<string>(StringComparer.Ordinal); int calls = 0; string Full(TypeDefinition t) { string n = m.GetString(t.Name); return t.GetDeclaringType().IsNil ? m.GetString(t.Namespace) + "." + n : Full(m.GetTypeDefinition(t.GetDeclaringType())) + "+" + n; }
    foreach (var h in m.MethodDefinitions) { var d = m.GetMethodDefinition(h); if (d.RelativeVirtualAddress == 0) continue; string at = Full(m.GetTypeDefinition(d.GetDeclaringType())) + "." + m.GetString(d.Name).Replace("<", "").Split('>')[0]; var il = pe.GetMethodBody(d.RelativeVirtualAddress).GetILBytes(); for (int i = 0; i + 4 < il.Length; i++) if (il[i] is 0x28 or 0x6F && risky.TryGetValue(BitConverter.ToInt32(il, i + 1), out string what)) { calls++; if (!free.Any(at.StartsWith) && !methods.Any(at.StartsWith)) bad2.Add(at + " asks " + what); } }
    Ok(bad2.Count == 0 && calls > 100, "only poses, scenes and the host's touch ask .NET's vectors for turns and lengths", $"{calls} calls; {string.Join("; ", bad2)}");
    var lumps = asm.GetType("Deepmaw.Core.Lump"); var turn = lumps.GetMethod("Turned", BindingFlags.NonPublic | BindingFlags.Static); double off = 0; for (int i = 0; i < 5000; i++) { float R() => r.NextSingle() * 2 - 1; var a = System.Numerics.Vector3.Normalize(new(R(), R(), R())); var v = 20 * new System.Numerics.Vector3(R(), R(), R()); float g = 3 * R(); off = Math.Max(off, (((System.Numerics.Vector3)turn.Invoke(null, new object[] { v, a, g })) - System.Numerics.Vector3.Transform(v, System.Numerics.Quaternion.CreateFromAxisAngle(a, g))).Length()); } Ok(off < 1e-4, "the lumps' own turning is the same turning", $"at most {off:0.0e+0} m off in 20");
}

// 3. the sums. After a wanted change of the rules: run with "store"
var sums = SameWorld.Sums(); string file = Path.Combine(AppContext.BaseDirectory, "../../../sums.txt"), now = string.Join("\n", sums.Select(q => $"{q.sum:x16} {q.what}")) + "\n"; var again = SameWorld.Sums(); Ok(again.SequenceEqual(sums), "twice on this PC: the same");
if (args.Contains("store")) { File.WriteAllText(file, now); Console.WriteLine("stored"); }
var old = File.Exists(file) ? File.ReadAllLines(file) : Array.Empty<string>(); var mine = now.TrimEnd().Split('\n'); for (int i = 0; i < mine.Length; i++) Ok(i < old.Length && old[i] == mine[i], "as stored: " + mine[i], i < old.Length && old[i] == mine[i] ? "" : "stored: " + (i < old.Length ? old[i] : "nothing"));
Console.WriteLine(bad == 0 ? "all passed" : bad + " FAIL"); return bad == 0 ? 0 : 1;
