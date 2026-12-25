using System; using System.Collections.Generic; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>Houses in a fight: they stop a ray until it is through, and the big attacks break them (core/Combat/Collateral.cs with core/City/Breaking.cs).</summary>
static class HouseChecks
{
    /// <summary>One house, seen as a box until it is first damaged.</summary>
    sealed class One : IHouses, ICover
    {
        public Building B; public House H; bool gone; public One(float x, float z, float y, float w, float d, float h) { B = new Building { X = x, Z = z, Y = y, W = w, D = d, H = h, Seed = 0.4f }; }
        public int Near(float x, float z, float r, Span<int> found) { if (gone || MathF.Abs(x - B.X) > B.W / 2 + r || MathF.Abs(z - B.Z) > B.D / 2 + r) return 0; found[0] = 0; return 1; }
        public House Open(int id) => H = new House(0, B.X, B.Y, B.Z, B.W, B.D, B.H); public void Gone(int id) => gone = true;
        public bool Solid(float x, float y, float z) => !gone && MathF.Abs(x - B.X) < B.W / 2 && MathF.Abs(z - B.Z) < B.D / 2 && y > B.Y && y < B.Y + B.H && (H == null || Full(x, y, z));
        bool Full(float x, float y, float z) { for (int k = 0; k < H.Cells.Length; k++) if (H.Cells[k] != 0) { var (a, b, c) = H.Middle(k); if (MathF.Abs(a - x) < 1.6f && MathF.Abs(b - y) < 1.8f && MathF.Abs(c - z) < 1.6f) return true; } return false; }
        public bool Blocks(float ax, float ay, float az, float bx, float by, float bz) { for (int i = 1; i < 40; i++) { float u = i / 40f; if (Solid(ax + (bx - ax) * u, ay + (by - ay) * u, az + (bz - az) * u)) return true; } return false; }
        public bool House(float x, float z, float reach, out float hx, out float hz, out float half) { hx = B.X; hz = B.Z; half = B.W / 2; return !gone; }
    }
    static (World w, Brawl b, One h, Monster a, Monster v, Collateral c) Scene(float r, float houseZ, float w0 = 40, float deep = 9, float tall = 30, bool two = true)
    {
        var w = new World(5); float y = w.Island.HeightAt(0, houseZ); var h = new One(0, houseZ, y, w0, deep, tall); var b = new Brawl { Walls = h }; var br = new Breaking(w, h); w.Systems.Add(br); w.Systems.Add(b); w.Fights = b; var c = new Collateral(b, null); w.Systems.Add(c);
        var a = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); b.Enter(a, Skill.Of(Level.Normal), false); Monster v = null; if (two) { v = w.Add(new Monster(Species.Gormaul, 0, 2 * houseZ, r, MathF.PI)); b.Enter(v, Skill.Of(Level.Normal), false); } return (w, b, h, a, v, c);
    }
    public static void Run(Action<string, bool, string> Check)
    {
        {
            var (w, b, h, a, v, c) = Scene(8, 32); a.Powers.SetLevel(Power.Ray, 3); float hurt = 0, lit = 0; for (int i = 0; i < 600 && hurt == 0; i++) { a.In.Breath = true; a.In.AimYaw = 0; a.In.AimPitch = 0; w.Step(); w.Events.Clear(); if (b[0].Beam.Lit && lit == 0) lit = w.Time; if (b.Health(1) < 0.999f) hurt = w.Time; }
            Check("house: a ray is stopped by it, bores through, and then hits who stands behind", lit > 0 && hurt - lit is > 0.15f and < 4 && c.Rooms > 0, $"through after {hurt - lit:F2} s, {c.Rooms} rooms");
        }
        {
            var (w, b, h, a, v, c) = Scene(3, 14, 40, 12); a.Powers.SetLevel(Power.Ray, 1); float t = 0; for (int i = 0; i < 400; i++) { a.In.Breath = true; w.Step(); w.Events.Clear(); if (b.Health(1) < 0.999f && t == 0) t = w.Time; }
            Check("house: a small one's ray needs more than two seconds for a house 12 m deep", t == 0 || t > 2, $"through after {t:F1} s, {c.Rooms} rooms");
        }
        { var (w, b, h, a, v, c) = Scene(9, 13.5f, 30, 9, 20, false) /* the wall is 1 R ahead: there the tail one sees comes round (its clip draws it in before the body) */; a.Powers.SetLevel(Power.Sweep, 2); a.In.Sweep = true; for (int i = 0; i < 180; i++) { w.Step(); w.Events.Clear(); } Check("house: a tail sweep tears rooms out of it", c.Rooms > 3, $"{c.Rooms} rooms"); }
        { var (w, b, h, a, v, c) = Scene(9, 22, 30, 9, 20, false); a.Powers.SetLevel(Power.Stomp, 3); a.In.Stomp = true; for (int i = 0; i < 240; i++) { w.Step(); w.Events.Clear(); } Check("house: a stomp breaks its foot", c.Rooms > 3, $"{c.Rooms} rooms"); }
        { var (w, b, h, a, v, c) = Scene(9, 16, 60, 12, 24, false); a.X = 0; a.Z = -4; a.Yaw = MathF.PI; a.KnockZ = 7 * a.R; for (int i = 0; i < 40; i++) { w.Step(); w.Events.Clear(); } Check("house: a body knocked against it goes into the wall", c.Rooms > 3, $"{c.Rooms} rooms"); }
        { var (w, b, h, a, v, c) = Scene(9, 18, 60, 12, 24, false); a.Yaw = MathF.PI; b[0].Down = 3; b[0].FallTime = b[0].Fall = 0.8f; for (int i = 0; i < 90; i++) { a.Yaw = MathF.PI; w.Step(); w.Events.Clear(); } Check("house: a beaten one that falls onto it breaks it", c.Rooms > 3, $"{c.Rooms} rooms"); }
        { var (w, b, h, a, v, c) = Scene(1.2f, 4, 30, 9, 20, false); a.Powers.SetLevel(Power.Sweep, 1); a.In.Sweep = true; for (int i = 0; i < 120; i++) { w.Step(); w.Events.Clear(); } Check("house: a small body only scratches it", c.Rooms == 0, ""); }
        { var w = new World(3); var t = new Town(w.Island, 3); var s = Streets.Of(t); int open = 0, inside = 0; for (int j = 0; j < s.Rows; j++) for (int i = 0; i < s.Columns; i++) if (s.Open(i, j)) { open++; if (t.Solid(s.X(i), w.Island.HeightAt(s.X(i), s.Z(j)) + 1, s.Z(j))) inside++; if (s.Open(i + 1, j) && t.Blocks(s.X(i), 3 + w.Island.HeightAt(s.X(i), s.Z(j)), s.Z(j), s.X(i + 1), 3 + w.Island.HeightAt(s.X(i + 1), s.Z(j)), s.Z(j))) inside++; if (s.Open(i, j + 1) && t.Blocks(s.X(i), 3 + w.Island.HeightAt(s.X(i), s.Z(j)), s.Z(j), s.X(i), 3 + w.Island.HeightAt(s.X(i), s.Z(j + 1)), s.Z(j + 1))) inside++; } Check("the real town: its crossings and the streets between them are free of houses", open > 60 && inside == 0, $"{open} crossings, {inside} blocked"); }
    }
}
