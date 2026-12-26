using Godot;
using System;
using System.Collections.Generic;

namespace Deepmaw.Ui;

/// <summary>Where the signs over the world and at the edge of the picture stand. The most important are placed first (who can swallow the player, then goals and prizes, other rivals, food), never more than Most; each takes the free place nearest to where it belongs, beside the panels and beside the others. Rivals for whom there is no room are counted on the sign of another one ("+2"). A sign stays or glides; if it has to go far it fades out and in.</summary>
public sealed class SignBoard
{
    public const int Most = 4; const float L = 46, Pace = 11;
    public sealed class Sign
    {
        public HudState.MarkKind Kind; public string Text = "", Species = ""; public int Key, More; public bool Edge, Label = true, Up; public Vector2 At, Dir = Vector2.Right; public float Wide, Alpha; internal Vector2 Goal; internal int Rank, Order; internal bool Live, Fresh; internal Vector2 Aim; internal bool Bare; internal float Wait;
        /// <summary>Everything it draws lies in here.</summary>
        public Rect2 Box => Around(At); internal Rect2 Around(Vector2 p) => !Edge ? new Rect2(p.X - (Label ? Mathf.Max(12, Wide / 2 + 3) : 12), p.Y - (Label ? 54 : 34), Label ? Mathf.Max(24, Wide + 6) : 24, Label ? 56 : 36) : !Label ? new Rect2(p.X - 18, p.Y - 18, 36, 36) : new Rect2(p.X - Mathf.Max(18, Wide / 2 + 3), p.Y - (Up ? 37 : 17), Mathf.Max(36, Wide + 6), 55);
    }
    /// <summary>What stands now, the most important first.</summary>
    public readonly List<Sign> Signs = new(); readonly List<Sign> pool = new(), want = new(); readonly List<Rect2> full = new(); Vector2 size;
    public IReadOnlyList<Rect2> Panels => full;
    public void Clear() { foreach (var s in Signs) s.Live = false; Signs.Clear(); pool.Clear(); }

    static int Rank(HudState S, in HudState.Mark m)
    {
        if (m.Kind != HudState.MarkKind.Rival) return m.Kind == HudState.MarkKind.Food ? 3 : 1; foreach (var r in S.Rivals) if (r.Species == m.Species && !r.Dead) { if (S.Foot != null ? r.Alarm > 0 : !r.Truce && r.Ratio <= 1 / HudState.Swallow) return 0; } return 2;
    }
    static int KeyOf(in HudState.Mark m) { int n = m.Text?.LastIndexOf("  ") ?? -1; return HashCode.Combine(m.Kind, m.Species, n > 0 ? string.GetHashCode(m.Text.AsSpan(0, n)) : 0); }

    /// <summary>One picture further. panels: what the HUD shows already; ring: the height of the ring's top and the room left under it.</summary>
    public void Lay(HudState S, Vector2 area, float top, float under, List<Rect2> panels, float dt)
    {
        if (area != size) { Clear(); size = area; } full.Clear(); full.AddRange(panels); foreach (var s in pool) { s.Fresh = false; s.More = 0; } want.Clear(); int most = area.Y < 480 ? Most - 1 : Most; var mid = new Vector2(area.X / 2, (top + area.Y - under) / 2); float hx = area.X / 2 - L, hy = MathF.Max(20, (area.Y - under - top) / 2);
        for (int i = 0; i < S.Marks.Count; i++)
        {
            var m = S.Marks[i]; var at = new Vector2(m.X, m.Y) * area; bool seen = !m.Off && at.X > 0 && at.X < area.X && at.Y > 0 && at.Y < area.Y, edge = m.Off || at.X < L || at.X > area.X - L || at.Y < top || at.Y > area.Y - under; if (m.Kind == HudState.MarkKind.Rival && seen && !m.Behind) continue;   /* one sees it: no sign. Behind a house one does not */
            int key = KeyOf(m); foreach (var o in want) if (o.Key == key) key++; Sign s = null; foreach (var o in pool) if (o.Key == key && !o.Fresh) { s = o; break; } if (s == null) pool.Add(s = new Sign { Key = key }); s.Fresh = true; if (s.Edge != edge) { s.Edge = edge; s.Live = false; } s.Kind = m.Kind; s.Species = m.Species; s.Text = m.Text ?? ""; s.Rank = Rank(S, m); s.Order = m.Near > 0 ? (int)m.Near : i; s.Label = true; s.Wide = s.Text.Length == 0 ? 0 : Width(s.Text) + (m.Kind == HudState.MarkKind.Rival ? 26 : 0) /* room for "+2" */;
            if (edge) { s.Dir = m.Off ? Vector2.FromAngle(m.Angle) : (at - mid).Normalized(); if (s.Dir == Vector2.Zero) s.Dir = Vector2.Up; s.Up = s.Dir.Y > (s.Up ? 0.3f : 0.5f); s.Goal = mid + s.Dir * MathF.Min(hx / MathF.Max(0.001f, MathF.Abs(s.Dir.X)), hy / MathF.Max(0.001f, MathF.Abs(s.Dir.Y))); float w = MathF.Max(18, s.Wide / 2 + 3) + 6; s.Goal.X = Mathf.Clamp(s.Goal.X, w, MathF.Max(w, area.X - w)); } else s.Goal = at; want.Add(s);
        }
        want.Sort(static (a, b) => a.Rank != b.Rank ? a.Rank - b.Rank : a.Order - b.Order); foreach (var s in Signs) if (!s.Fresh) s.Live = false; Signs.Clear();
        /* the way to the food is not lost for a third harmless rival: that one is counted */
        if (want.Count > most && want[most - 1].Rank == 2) { bool other = false; for (int i = 0; i < most - 1; i++) other |= want[i].Kind == HudState.MarkKind.Rival && want[i].Edge; for (int i = most; other && i < want.Count; i++) if (want[i].Rank == 3) { (want[i], want[most - 1]) = (want[most - 1], want[i]); break; } }
        /* what lies in the picture stands where it lies; the others make room */
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < want.Count; i++) { var s = want[i]; if (s.Edge == (pass == 0)) continue; if (i >= most) { s.Live = false; continue; } if (pass == 0 ? Stand(s) : Find(s, mid, dt)) { s.Live = true; Signs.Add(s); full.Add(s.Box); } else { s.Live = false; if (pass == 1) Counted(s); } }
        for (int i = most; i < want.Count; i++) if (want[i].Edge) Counted(want[i]);
        foreach (var s in Signs) s.Alpha = MathF.Min(1, s.Alpha + dt * 5); for (int i = pool.Count - 1; i >= 0; i--) if (!pool[i].Fresh) pool.RemoveAt(i); Signs.Sort(static (a, b) => a.Rank != b.Rank ? a.Rank - b.Rank : a.Order - b.Order);
    }
    static float Width(string t) => UiStyle.Font(800).GetStringSize(t, HorizontalAlignment.Left, -1, Block.Px(14)).X;
    bool Stand(Sign s) { s.At = s.Goal; if (!s.Live) s.Alpha = 0; if (Free(s, s.At, true)) return true; s.Label = false; return Free(s, s.At, true); }
    /// <summary>Two signs keep three pixels between them. signs: only the others count, a thing that is seen may lie behind a panel.</summary>
    bool Free(Sign s, Vector2 p, bool signs = false) { var r = s.Around(p); if (!signs && !new Rect2(4, 4, size.X - 8, size.Y - 8).Encloses(r)) return false; r = r.Grow(1.5f); for (int i = signs ? full.Count - Signs.Count : 0; i < full.Count; i++) if (r.Intersects(full[i].Grow(1.5f))) return false; return true; }
    float Cost(Sign s, Vector2 p, Vector2 mid) { var o = (p - mid) / (size * 0.17f); return p.DistanceTo(s.Goal) + (o.LengthSquared() < 1 ? 90 : 0) /* not on the hero */; }
    /// <summary>In a very small window there may be room for the arrow only.</summary>
    bool Find(Sign s, Vector2 mid, float dt) { s.Label = !s.Bare || s.Wait <= 0; if (s.Bare) s.Wait -= dt; if (s.Label && Seek(s, mid, dt)) { s.Bare = false; return true; } if (!s.Bare || s.Wait <= 0) { s.Bare = true; s.Wait = 0.8f; } s.Label = false; return Seek(s, mid, dt); }
    bool Seek(Sign s, Vector2 mid, float dt)
    {
        Vector2 to = s.Goal; bool found = Free(s, to); if (!found)
        {
            float best = 1e9f; for (int ring = 1; ring < 46 && ring * 9 < best; ring++) { int n = Math.Min(40, 8 + 2 * ring); for (int k = 0; k < n; k++) { var p = s.Goal + Vector2.FromAngle(k * Mathf.Tau / n) * ring * 9; float c = Cost(s, p, mid); if (c < best && Free(s, p)) { best = c; to = p; found = true; } } }
            if (!found) return false; if (s.Live && Free(s, s.Aim) && Cost(s, s.Aim, mid) < best + 30) to = s.Aim;   /* it does not hop between two places that are as good */
        }
        s.Aim = to; if (!s.Live) { s.At = to; s.Alpha = 0; return true; }
        var next = s.At.DistanceTo(to) > 0.22f * size.X ? new Vector2(-999, 0) : s.At.Lerp(to, 1 - MathF.Exp(-Pace * dt)); if (Free(s, next)) s.At = next; else { s.At = to; s.Alpha = 0; } return true;
    }
    /// <summary>No room for this one: a rival is counted on the sign of the rival nearest to it.</summary>
    void Counted(Sign s) { if (s.Kind != HudState.MarkKind.Rival) return; Sign b = null; float bd = 1e9f; foreach (var o in Signs) if (o.Edge && o.Kind == HudState.MarkKind.Rival && o.Goal.DistanceTo(s.Goal) is var d && d < bd) { bd = d; b = o; } if (b != null) b.More++; }

    public void Draw(Block b, Func<string, Color> colour)
    {
        foreach (var s in Signs)
        {
            var col = new Color(s.Kind == HudState.MarkKind.Rival ? colour(s.Species) : s.Kind == HudState.MarkKind.Food ? UiStyle.Bone /* white: SKRITCH is green */ : UiStyle.Gold, s.Alpha); var dark = new Color(0, 0, 0, 0.6f * s.Alpha); var white = new Color(Colors.White, s.Alpha); var at = s.At; string t = s.More > 0 ? $"{s.Text}  +{s.More}" : s.Text;
            if (s.Edge) { var d = s.Dir; var o = d.Orthogonal(); b.DrawColoredPolygon(new[] { at + d * 17, at - d * 9 + o * 13, at - d * 9 - o * 13 }, dark); b.DrawColoredPolygon(new[] { at + d * 13, at - d * 7 + o * 9.5f, at - d * 7 - o * 9.5f }, col); if (s.Label) b.Say(t, at.X, at.Y + (s.Up ? -21 : 32), 14, 800, white, 0, 0.65f * s.Alpha); continue; }
            if (s.Kind == HudState.MarkKind.Bounty) { b.Star(at - new Vector2(0, 16), 17, dark); b.Star(at - new Vector2(0, 16), 13, col); } else { b.DrawColoredPolygon(new[] { at, at + new Vector2(-10, -15), at + new Vector2(0, -30), at + new Vector2(10, -15) }, dark); b.DrawColoredPolygon(new[] { at + new Vector2(0, -4), at + new Vector2(-7, -15), at + new Vector2(0, -26), at + new Vector2(7, -15) }, col); }
            if (s.Label) b.Say(t, at.X, at.Y - 38, 14, 800, white, 0, 0.65f * s.Alpha);
        }
    }
}
