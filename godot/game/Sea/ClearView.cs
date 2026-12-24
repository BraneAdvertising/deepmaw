using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Tells the water in the air (shaders/sea/clear.gdshaderinc) whom it must not hide: the hero (or whoever is watched) and the nearest other monster within twelve of his radii.</summary>
public static class ClearView
{
    public static void Set(World w, Monster hero, Vector4? watched = null)
    {
        Monster near = null; float best = 144 * hero.R * hero.R; for (int i = 0; i < w.Monsters.Count; i++) { var m = w.Monsters[i]; if (m == hero || !m.Alive || m.Hidden) continue; float dx = m.X - hero.X, dz = m.Z - hero.Z, d = dx * dx + dz * dz; if (d < best + m.R * m.R) { best = d; near = m; } }
        RenderingServer.GlobalShaderParameterSet(Names.Of("sea_hero"), watched is { } v ? v : Of(hero)); RenderingServer.GlobalShaderParameterSet(Names.Of("sea_foe"), near == null ? default : Of(near));
    }
    static Vector4 Of(Monster m) => new(m.X, m.Y + 1.15f * m.R, m.Z, m.R);
}
