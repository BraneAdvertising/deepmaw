using System;

namespace Deepmaw.Core.Body;

/// <summary>What the feet stand on in a match: the island and, as in the rules (Monster.Fall), low roofs and rubble. A foot beside the edge of a roof the body stands on hangs a little over it instead of reaching for the street.</summary>
public sealed class WorldGround : IGround
{
    readonly Island isle; readonly World world; readonly Monster who; public WorldGround(Island i, World w = null, Monster m = null) { isle = i; world = w; who = m; }
    public void Keep(ref float x, ref float z) { if (world?.Obstacles != null && who != null) who.Walls(world, ref x, ref z); }
    public float HeightAt(float x, float z, float y)
    {
        float g = isle.HeightAt(x, z); if (world?.Obstacles == null || who == null || who.R > 60 /* no house is a step for that */) return g; float r = who.R, own = isle.HeightAt(who.X, who.Z);
        float top = MathF.Max(y, who.Y), roof = who.Breaks(world) ? world.Obstacles.FloorOver(x, z, top + 0.3f * r, who.Y + 0.05f * r) : world.Obstacles.FloorAt(x, z, top + 0.3f * r, 0); if (!float.IsNaN(roof) && roof > g) g = roof; bool up = !who.Air && who.Depth <= 0 && who.Y > own + 0.3f * r; return up && g < who.Y - 0.55f * r ? who.Y - 0.3f * r : g;
    }
}
