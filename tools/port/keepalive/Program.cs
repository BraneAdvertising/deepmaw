// Repairs the engine's C# layer in a packed game: dotnet run --project tools/port/keepalive <GodotSharp.dll> [more ...]
// GodotSharp hands the engine bare addresses of objects and does not hold the objects themselves. In optimised code the garbage collector may free one whose last use is that very call, while the engine works with it: the game dies now and then
// (docs/AI_LOG.md, 24 December). Every method that calls the engine gets GC.KeepAlive for itself and for each argument that is an object, after the call and before it returns. It costs nothing measurable: KeepAlive does nothing but be there.
// Second repair: what the collector finds dead, it gives back to the engine on its own thread, while the main thread works with the same object. The finalizer reads the object's handle, looks at it and frees it; if the main thread has just been given that handle, or
// a new one, a handle is read after it was freed or freed twice, and .NET's table of handles is broken ("Handle is not initialized", now and then a death without a word). Now the finalizer only puts the object into a queue, and the main thread gives back a share of
// them in every picture (ScriptManagerBridge.FrameCallback) and the rest when the engine closes.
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
    /* --- the second repair --- */
    {
        var idis = new TypeReference("System", "IDisposable", m, core); var qt = new GenericInstanceType(m.ImportReference(typeof(System.Collections.Concurrent.ConcurrentQueue<>))) { GenericArguments = { idis } }; qt.ElementType.Scope = m.AssemblyReferences.FirstOrDefault(r => r.Name == "System.Collections.Concurrent") ?? qt.ElementType.Scope;
        foreach (var x in m.AssemblyReferences.Where(r => r.Name == "System.Private.CoreLib").ToList()) m.AssemblyReferences.Remove(x); var T0 = qt.ElementType.GenericParameters[0];
        MethodReference Q(string name, TypeReference ret, params ParameterDefinition[] ps) { var r = new MethodReference(name, ret, qt) { HasThis = true }; foreach (var p in ps) r.Parameters.Add(p); return r; }
        var give = new TypeDefinition("Godot", "DeepmawGivesBack", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, m.TypeSystem.Object); var q = new FieldDefinition("q", FieldAttributes.Static | FieldAttributes.Private | FieldAttributes.InitOnly, qt); give.Fields.Add(q); var V = m.TypeSystem.Void; var I = m.TypeSystem.Int32;
        MethodDefinition New(string name, MethodAttributes at, TypeReference ret) { var f = new MethodDefinition(name, at | MethodAttributes.Static | MethodAttributes.HideBySig, ret); give.Methods.Add(f); f.Body.InitLocals = true; return f; }
        var ctor = New(".cctor", MethodAttributes.Private | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, V).Body.GetILProcessor(); ctor.Emit(OpCodes.Newobj, Q(".ctor", V)); ctor.Emit(OpCodes.Stsfld, q); ctor.Emit(OpCodes.Ret);
        var put = New("Put", MethodAttributes.Public, V); put.Parameters.Add(new ParameterDefinition("d", ParameterAttributes.None, idis)); var c = put.Body.GetILProcessor(); c.Emit(OpCodes.Ldsfld, q); c.Emit(OpCodes.Ldarg_0); c.Emit(OpCodes.Callvirt, Q("Enqueue", V, new ParameterDefinition(T0))); c.Emit(OpCodes.Ret);
        var waiting = New("get_Waiting", MethodAttributes.Public, I); c = waiting.Body.GetILProcessor(); c.Emit(OpCodes.Ldsfld, q); c.Emit(OpCodes.Callvirt, Q("get_Count", I)); c.Emit(OpCodes.Ret);
        /* for (n = all ? int.MaxValue : waiting / 16 + 64; n > 0 && q.TryDequeue(out d); n--) d.Dispose(); */
        var some = New("Some", MethodAttributes.Public, V); some.Parameters.Add(new ParameterDefinition("all", ParameterAttributes.None, m.TypeSystem.Boolean)); some.Body.Variables.Add(new VariableDefinition(I)); some.Body.Variables.Add(new VariableDefinition(idis)); c = some.Body.GetILProcessor();
        var few = c.Create(OpCodes.Call, waiting); var set = c.Create(OpCodes.Stloc_0); var top = c.Create(OpCodes.Ldloc_0); var end = c.Create(OpCodes.Ret); var disp = new MethodReference("Dispose", V, idis) { HasThis = true };
        c.Emit(OpCodes.Ldarg_0); c.Emit(OpCodes.Brfalse, few); c.Emit(OpCodes.Ldc_I4, int.MaxValue); c.Emit(OpCodes.Br, set); c.Append(few); c.Emit(OpCodes.Ldc_I4, 16); c.Emit(OpCodes.Div); c.Emit(OpCodes.Ldc_I4, 64); c.Emit(OpCodes.Add); c.Append(set);
        c.Append(top); c.Emit(OpCodes.Ldc_I4_0); c.Emit(OpCodes.Ble, end); c.Emit(OpCodes.Ldsfld, q); c.Emit(OpCodes.Ldloca, some.Body.Variables[1]); c.Emit(OpCodes.Callvirt, Q("TryDequeue", m.TypeSystem.Boolean, new ParameterDefinition("d", ParameterAttributes.Out, new ByReferenceType(T0)))); c.Emit(OpCodes.Brfalse, end);
        c.Emit(OpCodes.Ldloc_1); c.Emit(OpCodes.Callvirt, disp); c.Emit(OpCodes.Ldloc_0); c.Emit(OpCodes.Ldc_I4_1); c.Emit(OpCodes.Sub); c.Emit(OpCodes.Stloc_0); c.Emit(OpCodes.Br, top); c.Append(end); m.Types.Add(give);
        int gives = 0; foreach (var name in new[] { "Godot.GodotObject", "Godot.Collections.Array", "Godot.Collections.Dictionary" })
        {
            /* ~T() { Dispose(false); } becomes: put this into the queue */
            var f = m.GetType(name).Methods.Single(x => x.Name == "Finalize"); var call = f.Body.Instructions.Single(i => i.Operand is MethodReference { Name: "Dispose" } r && r.Parameters.Count == 1); if (call.Previous.OpCode != OpCodes.Ldc_I4_0 || call.Previous.Previous.OpCode != OpCodes.Ldarg_0) throw new Exception("another finalizer: " + name);
            call.Previous.OpCode = OpCodes.Nop; call.OpCode = OpCodes.Call; call.Operand = put; gives++;
        }
        /* the first instruction makes room for: Some(all); and comes again after it (whoever jumps to it, and the try that begins with it, still begin there) */
        void First(string type, string method, bool all)
        {
            var f = m.GetType(type).Methods.Single(x => x.Name == method); var il = f.Body.GetILProcessor(); var at = f.Body.ExceptionHandlers.Count > 0 ? f.Body.ExceptionHandlers[0].TryStart : f.Body.Instructions[0]; var again = il.Create(OpCodes.Nop); again.OpCode = at.OpCode; again.Operand = at.Operand; var call = il.Create(OpCodes.Call, some);
            at.OpCode = all ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0; at.Operand = null; il.InsertAfter(at, call); il.InsertAfter(call, again); gives++;
        }
        First("Godot.Bridge.ScriptManagerBridge", "FrameCallback", false); First("Godot.DisposablesTracker", "OnGodotShuttingDown", true); if (gives != 5) throw new Exception("not all places found"); Console.WriteLine($"  given back on the main thread: {gives} places changed");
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
