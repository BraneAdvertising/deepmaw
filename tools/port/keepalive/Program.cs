// Repairs the engine's C# layer in a packed game: dotnet run --project tools/port/keepalive <GodotSharp.dll> [more ...]
// GodotSharp hands the engine bare addresses of objects and does not hold the objects themselves. In optimised code the garbage collector may free one whose last use is that very call, while the engine works with it: the game dies now and then
// (docs/AI_LOG.md, 24 December). Every method that calls the engine gets GC.KeepAlive for itself and for each argument that is an object, after the call and before it returns. It costs nothing measurable: KeepAlive does nothing but be there.
// It also holds the empty Array or Dictionary such a method makes for an argument left out (`argument ?? new()`).
using System; using System.Collections.Generic; using System.IO; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil; using Mono.Cecil.Rocks;
const string Engine = "4.8.0"; int failed = 0;   // looked at by hand for this version; a new one: read the numbers it prints, run tools/port/hammer.sh, then change this
static bool Calls(MethodDefinition f) => f.Body.Instructions.Any(i => i.Operand is MethodReference r && (r.DeclaringType.Namespace.StartsWith("Godot.NativeInterop") || r.DeclaringType.FullName == "Godot.NativeCalls" || r.Name is "GetPtr" or "get_NativeInstance" or "get_NativeValue" or "get_NativeVar"));
foreach (var path in args)
{
    using var dir = new DefaultAssemblyResolver(); dir.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); using var a = AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(path)), new ReaderParameters { AssemblyResolver = dir }); var m = a.MainModule;
    if (m.Types.Any(t => t.Name == "DeepmawKeepsAlive")) { Console.WriteLine($"{path}: done before"); continue; }
    string version = a.CustomAttributes.FirstOrDefault(c => c.AttributeType.Name == "AssemblyInformationalVersionAttribute")?.ConstructorArguments[0].Value as string ?? "?"; if (version.Split('+', '-')[0] != Engine) { Console.WriteLine($"FAIL: {path} is version {version}, this repair was checked for {Engine}"); failed = 1; continue; }
    var core = m.TypeSystem.CoreLibrary; var hold = new MethodReference("KeepAlive", m.TypeSystem.Void, new TypeReference("System", "GC", m, core)) { HasThis = false }; hold.Parameters.Add(new ParameterDefinition(m.TypeSystem.Object));
    var hasRefs = new MethodReference("IsReferenceOrContainsReferences", m.TypeSystem.Boolean, new TypeReference("System.Runtime.CompilerServices", "RuntimeHelpers", m, core)) { HasThis = false }; hasRefs.GenericParameters.Add(new GenericParameter("T", hasRefs));
    int methods = 0, objects = 0, inside = 0, generic = 0, made = 0, unheld = 0;
    /* what there is to hold in a parameter: an object; the objects inside a value of the engine (Variant, Callable, Signal ...); a T, if it turns out to be an object */
    static bool Plain(TypeReference t) => t.IsByReference || t.IsPointer || t.IsFunctionPointer || t.IsPrimitive;
    List<FieldDefinition> Inner(TypeReference t) => t.IsValueType && !t.IsGenericInstance && t.Resolve() is { IsEnum: false } d && d.Module == m ? d.Fields.Where(x => !x.IsStatic && !Plain(x.FieldType) && !x.FieldType.IsValueType && !x.FieldType.IsGenericParameter).ToList() : new();
    foreach (var t in m.GetTypes().ToList()) foreach (var f in t.Methods.Where(f => f.HasBody && !(f.IsConstructor && f.IsStatic)).ToList())
    {
        if (f.Name == "Finalize" || !Calls(f)) continue; bool self = f.HasThis && !t.IsValueType; var ps = f.Parameters.Where(p => !Plain(p.ParameterType) && (p.ParameterType.IsGenericParameter || !p.ParameterType.IsValueType || Inner(p.ParameterType).Count > 0)).ToList();
        if (ps.Count == 0 && !self) continue; var rets = f.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList(); if (rets.Count == 0) { if (!f.Body.Instructions.Any(i => i.OpCode == OpCodes.Throw || i.OpCode == OpCodes.Br || i.OpCode == OpCodes.Br_S)) { unheld++; Console.WriteLine($"unheld: {f.FullName}"); } continue; }
        var il = f.Body.GetILProcessor(); f.Body.SimplifyMacros();
        /* argument ?? new(): ldarg, dup, brtrue L, pop, newobj, L: ...   the new one is stored in the argument, so that it is held like one that was passed */
        foreach (var n in f.Body.Instructions.Where(i => i.OpCode == OpCodes.Newobj && i.Previous?.OpCode == OpCodes.Pop && i.Previous.Previous is { } b && b.OpCode == OpCodes.Brtrue && b.Previous?.OpCode == OpCodes.Dup && b.Previous.Previous is { } l && l.OpCode == OpCodes.Ldarg).ToList())
        { var p = (ParameterDefinition)n.Previous.Previous.Previous.Previous.Operand; if (!ps.Contains(p)) continue; var d = il.Create(OpCodes.Dup); il.InsertAfter(n, d); il.InsertAfter(d, il.Create(OpCodes.Starg, p)); made++; }
        foreach (var ret in rets)
        {
            /* the ret itself becomes the first of the holds: whoever jumps to it still arrives before them */
            ret.OpCode = OpCodes.Nop; ret.Operand = null; var at = ret; void Add(Instruction i) { il.InsertAfter(at, i); at = i; }
            if (self) { Add(il.Create(OpCodes.Ldarg, f.Body.ThisParameter)); Add(il.Create(OpCodes.Call, hold)); objects++; }
            foreach (var p in ps)
            {
                if (p.ParameterType.IsGenericParameter) { var skip = il.Create(OpCodes.Nop); var q = new GenericInstanceMethod(hasRefs); q.GenericArguments.Add(p.ParameterType); Add(il.Create(OpCodes.Call, q)); Add(il.Create(OpCodes.Brfalse, skip)); Add(il.Create(OpCodes.Ldarg, p)); Add(il.Create(OpCodes.Box, p.ParameterType)); Add(il.Create(OpCodes.Call, hold)); Add(skip); generic++; }
                else if (p.ParameterType.IsValueType) foreach (var x in Inner(p.ParameterType)) { if (x.IsPrivate) x.Attributes = x.Attributes & ~FieldAttributes.FieldAccessMask | FieldAttributes.Assembly; /* else only its own type may read it */ Add(il.Create(OpCodes.Ldarga, p)); Add(il.Create(OpCodes.Ldfld, x)); Add(il.Create(OpCodes.Call, hold)); inside++; }
                else { Add(il.Create(OpCodes.Ldarg, p)); Add(il.Create(OpCodes.Call, hold)); objects++; }
            }
            Add(il.Create(OpCodes.Ret));
        }
        f.Body.OptimizeMacros(); methods++; if (!f.Body.Instructions.Any(i => i.Operand is MethodReference { Name: "KeepAlive" })) { unheld++; Console.WriteLine($"unheld: {f.FullName}"); }
    }
    m.Types.Add(new TypeDefinition("Godot", "DeepmawKeepsAlive", TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, m.TypeSystem.Object)); var o = new MemoryStream(); a.Write(o); File.WriteAllBytes(path, o.ToArray());
    /* .NET itself translates every method of the result: one that is not valid shows here and not in the game */
    int wrong = 0, sound = 0; var load = new System.Runtime.Loader.AssemblyLoadContext("check", true); var made2 = load.LoadFromStream(new MemoryStream(o.ToArray())); const System.Reflection.BindingFlags All = (System.Reflection.BindingFlags)62;
    foreach (var t in made2.GetTypes()) foreach (var f in t.GetMethods(All)) { if (f.IsAbstract || f.GetMethodBody() == null || f.DeclaringType != t) continue; try { if (t.ContainsGenericParameters || f.ContainsGenericParameters) { if (Open(t, f) is not { } g) continue; System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(g.MethodHandle, g.DeclaringType.IsGenericType ? g.DeclaringType.GetGenericArguments().Select(x => x.TypeHandle).ToArray() : null); } else System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(f.MethodHandle); sound++; } catch (Exception e) when (e is InvalidProgramException or FieldAccessException or MethodAccessException or MissingMethodException or TypeLoadException) { if (wrong++ < 5) Console.WriteLine($"not valid: {t}.{f.Name}: {e.Message}"); } catch (Exception) { } }
    /* open types are tried with string */
    static System.Reflection.MethodBase Open(Type t, System.Reflection.MethodInfo f) { try { if (t.ContainsGenericParameters) { var c = t.MakeGenericType(t.GetGenericArguments().Select(_ => typeof(string)).ToArray()); f = (System.Reflection.MethodInfo)c.GetMethods((System.Reflection.BindingFlags)62).First(x => x.MetadataToken == f.MetadataToken); } return f.IsGenericMethodDefinition ? null : f; } catch (Exception) { return null; } }
    Console.WriteLine($"  translated {sound} methods, {wrong} not valid"); if (wrong > 0 || sound < 20000) { Console.WriteLine("FAIL: the changed library is not sound"); failed = 1; }
    Console.WriteLine($"{path}: version {version}; {methods} methods hold {objects} objects, {inside} inside values, {generic} of open type, {made} made for arguments left out; unheld {unheld}"); if (methods < 15000 || made < 200 || inside < 100 || unheld > 0) { Console.WriteLine("FAIL: not what was found when this was checked"); failed = 1; }
}
return failed;
