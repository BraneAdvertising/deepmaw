using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What stands on a pavement, in the order of game/Street/FurnitureView.cs.</summary>
public enum Thing : byte { Signal, Sign, Bin, Bench, Hydrant, Letterbox, Planter, Rack, Shelter, Table, Kiosk, Towel, Parasol, Net, Covered }

/// <summary>The things on the pavements. They are not food (computer players would hunt bins instead of eating): whoever is big enough walks them flat.</summary>
public sealed class Furniture : ISystem
{
    public readonly record struct Item(Thing What, float X, float Y, float Z, float Yaw, float Size, float CrossX, float CrossZ, bool AlongX);
    public readonly List<Item> All = new();
    /// <summary>Still stands.</summary>
    public bool[] Alive = Array.Empty<bool>();
    /// <summary>Four times a second: what stands under a body goes. A monster of radius R flattens what is up to its own size.</summary>
    public void Step(World w, float dt)
    {
        if (w.Tick % 15 != 0) return; foreach (var m in w.Monsters) { if (!m.Alive || m.R < 0.45f) continue; float reach = 0.62f * m.R; for (int i = 0; i < All.Count; i++) { if (!Alive[i]) continue; var q = All[i]; float dx = q.X - m.X, dz = q.Z - m.Z, r = reach + 0.35f * q.Size; if (q.Size > m.R || dx * dx + dz * dz > r * r || m.Y > q.Y + 1.5f * m.R) continue; Alive[i] = false; w.Emit(EventKind.Crush, q.X, q.Y, q.Z, q.Size, m.Id, -1); } }
    }
    static float Size(Thing t) => t switch { Thing.Signal => 1.6f, Thing.Shelter => 1.5f, Thing.Kiosk => 1.4f, Thing.Covered => 1.3f, Thing.Bench or Thing.Table or Thing.Rack => 0.7f, Thing.Sign => 0.6f, _ => 0.45f };

    public Furniture(World w, Town t)
    {
        var g = new Rng(0x5eed71u);
        void Put(Thing k, float x, float z, float yaw, float cx = 0, float cz = 0, bool alongX = false) { float y = t.Island.HeightAt(x, z); All.Add(new(k, x, y, z, yaw, Size(k), cx, cz, alongX)); }
        // on the beach: a towel under everybody who lies there, a parasol beside every third
        if (w.Crowd is { } c0) for (int k = 0; k < c0.At.Length; k++) if (c0.At[k] == Leisure.Lies) { float q = c0.Yaw[c0.FirstGuest + k]; Put(Thing.Towel, c0.HomeX[k] + 0.75f * MathF.Sin(q), c0.HomeZ[k] + 0.75f * MathF.Cos(q), q); if (k % 3 == 0) Put(Thing.Parasol, c0.HomeX[k] + 1.1f * MathF.Cos(q), c0.HomeZ[k] - 1.1f * MathF.Sin(q), q); }
        if (w.Crowd is { } c1) foreach (var (x, z, q) in c1.Nets) Put(Thing.Net, x, z, q);
        const float W = Town.BlockW, D = Town.BlockD; for (int r = 0; r < Town.Rows; r++) for (int c = 0; c < Town.Cols; c++)
            {
                int kind = t.At(c, r); if (kind == 0) continue; float x0 = Town.ColX(c), z0 = Town.RowZ(r); bool first = c == Town.HalfCols, last = c == Town.HalfCols - 1;
                // lights: with traffic on the right every corner serves one way of coming to its crossing
                for (int k = 0; k < 4; k++)
                {
                    int a = (k & 1) == 0 ? 1 : -1, b = (k & 2) == 0 ? 1 : -1; float x = a > 0 ? x0 + 0.8f : x0 + W - 0.8f, z = b > 0 ? z0 + 0.8f : z0 + D - 0.8f, cx = a > 0 ? first ? 0 : x0 - Town.Street / 2 : last ? 0 : x0 + W + Town.Street / 2, cz = b > 0 ? z0 - Town.Street / 2 : z0 + D + Town.Street / 2;
                    if (cx == 0) x = a * 14.8f; bool along = a * b < 0; Put(Thing.Signal, x, z, along ? a > 0 ? MathF.PI / 2 : -MathF.PI / 2 : b > 0 ? 0 : MathF.PI, cx, cz, along);
                }
                if (kind == 2) for (float s = 7; s < W - 6; s += 9.5f)   // parks: benches along the winding path, now on this side, now on that (the path: Town.Meadow)
                {
                    float x = x0 + s, gx = MathF.Abs(x) - Town.HalfBoulevard; gx -= MathF.Floor(gx / Town.PitchX) * Town.PitchX; int b = ((int)(s / 9.5f) & 1) == 0 ? 1 : -1; Put(Thing.Bench, x, z0 + 28 + MathF.Sin(gx * 0.09f) * 9 + b * 2.5f, b > 0 ? MathF.PI : 0); if (s > 12 && b > 0) Put(Thing.Bin, x + 1.9f, z0 + 28 + MathF.Sin((gx + (x > 0 ? 1.9f : -1.9f)) * 0.09f) * 9 + 2.5f, MathF.PI);
                }
                for (int side = 0; side < 4; side++)
                {
                    bool ax = side < 2; float len = ax ? W : D; bool boulevard = side == 2 && first || side == 3 && last;   // yaw: the way to the road
                    for (float s = 9; s < len - 8; s += g.Range(5, 11))
                    {
                        float f = s / len; if (ax ? MathF.Min(MathF.Abs(f - 0.2f), MathF.Min(MathF.Abs(f - 0.72f), MathF.Min(MathF.Abs(f - 0.8f), MathF.Abs(f - 0.28f)))) * len < 1.6f : MathF.Min(MathF.Abs(f - 0.22f), MathF.Abs(f - 0.78f)) * len < 1.6f) continue;
                        float u = g.Next(), At = 0.75f; Thing k; if (boulevard && MathF.Abs(s - len / 2) < 5) { if (All.Count > 0 && All[^1].What == Thing.Shelter) continue; k = Thing.Shelter; At = 1.6f; }
                        else if (u < 0.17f) k = Thing.Bin; else if (u < 0.31f) { k = Thing.Bench; At = 0.9f; } else if (u < 0.38f) k = Thing.Hydrant; else if (u < 0.42f) k = Thing.Letterbox; else if (u < 0.6f) k = Thing.Planter; else if (u < 0.69f) k = Thing.Rack; else if (u < 0.8f) k = Thing.Sign; else if (u < 0.9f && kind == 1) { k = Thing.Table; At = 2.65f; } else if (u < 0.93f && boulevard) { k = Thing.Kiosk; At = 5; } else continue;
                        float o = boulevard ? At - 8 : At; if (boulevard && k == Thing.Table) o = 2.65f;   // the boulevard's pavement is 8 m wider
                        float x = side switch { 0 or 1 => x0 + s, 2 => x0 + o, _ => x0 + W - o }, z = side switch { 0 => z0 + o, 1 => z0 + D - o, _ => z0 + s };
                        if (boulevard && k != Thing.Table && MathF.Abs(s - 3 - 12.5f * MathF.Round((s - 3) / 12.5f)) < 1.4f && At > 1) continue; Put(k, x, z, side switch { 0 => MathF.PI, 1 => 0, 2 => -MathF.PI / 2, _ => MathF.PI / 2 });
                    }
                }
            }
        // a car under its cover in the garden of every third house outside, where it stands clear of walls, trees and road. Last of all: the dice for who sits on which bench go by the number of the thing (Wrecks.cs, Seat)
        var gc = new Rng(0xc0a7u); foreach (var b in t.Buildings) if (Kind.Of(b.Shape) is { Name: "cottage" or "bungalow" or "villa" or "double" or "steep" }) { bool wants = gc.Chance(0.34f); int from = gc.Int(4); for (int k = 0; wants && k < 4; k++) { int side = (from + k) % 4; float ox = side == 0 ? 1 : side == 1 ? -1 : 0, oz = side == 2 ? 1 : side == 3 ? -1 : 0; if (side == Kind.Turn(b.Shape) switch { 0 => 2, 1 => 0, 2 => 3, _ => 1 }) continue; /* the front door */ float x = b.X + ox * (b.W / 2 + 1.7f), z = b.Z + oz * (b.D / 2 + 1.7f); if (!Free(x, z, oz, ox)) continue; Put(Thing.Covered, x, z, ox != 0 ? 0 : MathF.PI / 2); break; } }
        bool Free(float x, float z, float dx, float dz) { for (float s = -2.4f; s <= 2.4f; s += 1.2f) foreach (float o in new[] { -0.95f, 0.95f }) { float px = x + dx * s + dz * o, pz = z + dz * s + dx * o, y = t.Island.HeightAt(px, pz); if (!t.Garden(px, pz) || t.OutRoad(px, pz) || t.Solid(px, y + 0.5f, pz) || MathF.Abs(y - t.Island.HeightAt(x, z)) > 0.35f) return false; } foreach (var q in t.Trees) if ((q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z) < 9) return false; return true; }
        Alive = new bool[All.Count]; Array.Fill(Alive, true);
    }
}
