using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>The hunters of the sea (core/Combat/Hunters.cs) against one swimmer off the coast.</summary>
static class SeaChecks
{
    sealed class Sea
    {
        public readonly World W; public readonly Brawl B = new(); public readonly Hunters H; public readonly Monster M; public int Fins, Lunges, Mauls, Beaten; public Action Each; public float TellAt, GapLeast = 99;
        public Sea(uint seed, float r, float depth) { W = new World(seed); W.Systems.Add(B); H = new Hunters(W, B); W.Systems.Add(H); float d = W.Island.CoastAt(1); while (W.Island.HeightAt(MathF.Cos(1) * d, MathF.Sin(1) * d) > -depth && d < 6000) d += 2; Out = d; M = W.Add(new Monster(Species.Deepmaw, MathF.Cos(1) * d, MathF.Sin(1) * d, r)); B.Enter(M, Skill.Of(Level.Normal), false); }
        public readonly float Out; public Hunter One => H.All.FirstOrDefault(h => h.Live);
        public Sea Run(float seconds, Func<bool> until = null) { for (int i = 0; i < 60 * seconds && !(until?.Invoke() ?? false); i++) { Each?.Invoke(); W.Step(); foreach (var e in W.Events) { if (e.Kind == EventKind.Fin) Fins++; if (e.Kind == EventKind.Lunge) { Lunges++; TellAt = W.Time; } if (e.Kind == EventKind.Maul) { Mauls++; GapLeast = MathF.Min(GapLeast, W.Time - TellAt); } if (e.Kind == EventKind.Beaten) Beaten++; } W.Events.Clear(); } return this; }
        public void Aside() { var h = One; if (h == null || h.Mood is not (Chase.Tell or Chase.Rush)) { M.In.MoveX = M.In.MoveZ = 0; return; } M.In.MoveX = MathF.Cos(h.Yaw); M.In.MoveZ = -MathF.Sin(h.Yaw); M.In.Run = true; if (W.Island.HeightAt(M.X + 9 * M.In.MoveX * M.R, M.Z + 9 * M.In.MoveZ * M.R) > -8) { M.In.MoveX = -M.In.MoveX; M.In.MoveZ = -M.In.MoveZ; } }
    }
    public static void Run(Action<string, bool, string> Check)
    {
        { var s = new Sea(1, 2, 30).Run(39); Check("sea: nothing hunts in the first seconds", s.Fins == 0, $"{s.Out:F0} m out"); s.Run(160); Check("sea: a swimmer is seen first, warned, then bitten", s.Fins > 0 && s.Lunges > 0 && s.Mauls > 0 && s.GapLeast > 1, $"{s.Fins} hunters, {s.Lunges} warnings, {s.Mauls} bites in {s.W.Time:F0} s, first bite {s.GapLeast:F1} s after the warning, health {s.B.Health(0):F2}"); s.Run(400); Check("sea: they never fell anybody", s.B.Health(0) >= Army.Spare - 1e-4f && !s.B.Down(0), $"{s.Mauls} bites, health {s.B.Health(0):F2}"); }
        { int still = 0, aside = 0, w1 = 0, w2 = 0; for (uint k = 1; k <= 12; k++) { var a = new Sea(k, 2, 30).Run(150); still += a.Mauls; w1 += a.Lunges; var b = new Sea(k, 2, 30); b.Each = b.Aside; b.Run(150); aside += b.Mauls; w2 += b.Lunges; } float p = still / (float)w1, q = aside / (float)Math.Max(1, w2); Check("sea: who swims aside at the warning is mostly missed", q < 0.35f && p > 0.6f, $"{p:P0} of the rushes hit who stays, {q:P0} who swims aside"); }
        { var s = new Sea(2, 2, 30); s.M.X *= 0.2f; s.M.Z *= 0.2f; s.Run(150); Check("sea: nobody comes for one on land", s.Fins == 0, ""); }
        { var s = new Sea(3, 2, 30).Run(120, () => false); var t = new Sea(3, 2, 30); t.Run(120, () => t.One is { Mood: Chase.Tell }); var h = t.One; float want = h?.Length ?? 0; int bites = 0; t.Each = () => { if (h == null || !h.Live) return; t.M.X = h.X - MathF.Sin(h.Yaw) * 0.1f; t.M.Z = h.Z - MathF.Cos(h.Yaw) * 0.1f; t.M.In.Bite = true; bites++; }; t.Run(20, () => h == null || !h.Live || h.Mood == Chase.Flee); Check("sea: who bites back drives it off", h != null && (!h.Live || h.Mood == Chase.Flee), $"a hunter of {want:F0} m, health {h?.Health:F2} after {bites / 60f:F1} s"); }
        { var s = new Sea(4, 2, 30).Run(120, () => false); s = new Sea(4, 2, 30); s.Run(120, () => s.One != null); var h = s.One; float before = s.M.Mass + s.M.Stomach; h.Length = 6 * s.M.R; s.M.X = h.X; s.M.Z = h.Z; s.M.Yaw = h.Yaw; s.M.In.Bite = true; s.Run(0.2f); Check("sea: one that is small enough is food", !h.Live && s.Beaten == 1 && s.M.Mass + s.M.Stomach > before, $"{(s.M.Mass + s.M.Stomach) / before:F2} times the mass"); }
        { double Sum(uint k) { var s = new Sea(k, 2, 30).Run(120); return s.H.All.Sum(h => h.X + h.Z) + s.B.Health(0) + s.Mauls; } Check("sea: same seed, same hunters", Sum(5) == Sum(5), ""); }
        { var s = new Sea(6, 2, 30).Run(60); long a = GC.GetAllocatedBytesForCurrentThread(); s.Run(60); a = GC.GetAllocatedBytesForCurrentThread() - a; Check("sea: no garbage", a < 20000, $"{a} bytes in 3600 steps"); }
    }
}
