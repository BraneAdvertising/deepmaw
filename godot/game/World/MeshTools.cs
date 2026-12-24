using System;
using Godot;

namespace Deepmaw;

/// <summary>The only place where a mesh gets its points. Never call ArrayMesh.AddSurfaceFromArrays directly: when blend shapes or levels of detail are left out, the engine's C# layer makes empty containers for them that nobody holds while the engine
/// reads them. In optimised code the garbage collector may free them in that very moment, and the program dies ("malloc_consolidate(): unaligned fastbin chunk", "Parameter mem is null" or without a word). Seen at PeopleSet; proof in docs/AI_LOG.md, 24 December.</summary>
public static class MeshTools
{
    static readonly Godot.Collections.Array<Godot.Collections.Array> noShapes = new(); static readonly Godot.Collections.Dictionary noLevels = new();
    public static void Surface(this ArrayMesh m, Mesh.PrimitiveType kind, Godot.Collections.Array arrays, Godot.Collections.Array<Godot.Collections.Array> shapes = null, Godot.Collections.Dictionary levels = null, Mesh.ArrayFormat flags = 0)
    {
        shapes ??= noShapes; levels ??= noLevels; m.AddSurfaceFromArrays(kind, arrays, shapes, levels, flags); GC.KeepAlive(arrays); GC.KeepAlive(shapes); GC.KeepAlive(levels); GC.KeepAlive(m);
    }
}
