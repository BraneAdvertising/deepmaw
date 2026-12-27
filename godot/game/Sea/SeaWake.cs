using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Churned water behind every body that swims, drawn into a square picture round the hero: it bends with the path and fades where it was made. The picture is addressed in world places and wraps round, so nothing slides.</summary>
public sealed class SeaWake
{
    const int S = 256; readonly float[] f = new float[S * S]; readonly byte[] b = new byte[S * S * 2]; readonly float[] arm = new float[S * S]; readonly ImageTexture tex; readonly Image img; float side; int cx, cz; bool blank = true;
    public Texture2D Texture => tex; public Vector3 At => new(cx * Cell, cz * Cell, side); float Cell => side / S;
    public SeaWake() { img = Image.CreateFromData(S, S, false, Image.Format.Rg8, b); tex = ImageTexture.CreateFromImage(img); }
    static int W(int i) => i & (S - 1);
    /// <summary>Moves the square with the hero and lets the foam die away. Call before the bodies are drawn in.</summary>
    public void Begin(float x, float z, float r, float dt)
    {
        tick = dt; float want = 48 * MathF.Max(r, 0.4f); if (side == 0 || want > side * 1.6f || want < side * 0.6f) Resize(want, x, z);
        int nx = Mathf.RoundToInt(x / Cell), nz = Mathf.RoundToInt(z / Cell);
        if (Math.Abs(nx - cx) >= S || Math.Abs(nz - cz) >= S) { Array.Clear(f); cx = nx; cz = nz; }
        while (cx != nx) { int g = Math.Sign(nx - cx), c = W(g > 0 ? cx + S / 2 : cx - S / 2 - 1); for (int j = 0; j < S; j++) f[j * S + c] = 0; cx += g; }
        while (cz != nz) { int g = Math.Sign(nz - cz), c = W(g > 0 ? cz + S / 2 : cz - S / 2 - 1); Array.Clear(f, c * S, S); cz += g; }
        float k = MathF.Exp(-dt / (1.2f + 1.0f * MathF.Sqrt(r))); blank = true; for (int i = 0; i < f.Length; i++) { f[i] *= k; if (f[i] > 0.02f) blank = false; }
    }
    float[] old;
    /// <summary>He has grown: the square takes in more. The foam that lies on the water stays where it lies; before, all of it was gone in one picture.</summary>
    void Resize(float want, float x, float z)
    {
        float had = Cell; int ox = cx, oz = cz; bool any = side > 0; side = want; cx = Mathf.RoundToInt(x / Cell); cz = Mathf.RoundToInt(z / Cell); if (!any) { Array.Clear(f); return; }
        old ??= new float[S * S]; Array.Copy(f, old, f.Length); for (int j = cz - S / 2; j < cz + S / 2; j++) for (int i = cx - S / 2; i < cx + S / 2; i++) { int a = Mathf.RoundToInt(i * Cell / had), b = Mathf.RoundToInt(j * Cell / had); f[W(j) * S + W(i)] = a >= ox - S / 2 && a < ox + S / 2 && b >= oz - S / 2 && b < oz + S / 2 ? old[W(b) * S + W(a)] : 0; }
    }
    /* the arms: every body drops a mark at each shoulder a few times a second; the marks run outward with the wave they belong to and fade */
    const int Marks = 384; readonly float[] mx = new float[Marks], mz = new float[Marks], ox = new float[Marks], oz = new float[Marks], age = new float[Marks], mr = new float[Marks], mk = new float[Marks]; int nextMark; readonly System.Collections.Generic.Dictionary<int, (float x, float z)> last = new();
    void Drop(Monster m, float pace)
    {
        if (last.TryGetValue(m.Id, out var l)) { float dx = m.X - l.x, dz = m.Z - l.z, d2 = dx * dx + dz * dz; if (d2 < 0.06f * m.R * m.R) return; int n = d2 < 36 * m.R * m.R ? Math.Min(24, (int)(MathF.Sqrt(d2) / (0.245f * m.R))) : 1; for (int i = 1; i < n; i++) { float t = 1 - i / (float)n; Mark(m, pace, l.x + dx * i / n, l.z + dz * i / n, t * MathF.Sqrt(d2) / MathF.Max(0.1f, m.SpeedNow)); } }   // a slow picture leaves no gaps in the line
        last[m.Id] = (m.X, m.Z); Mark(m, pace, m.X, m.Z, 0);
    }
    void Mark(Monster m, float pace, float px, float pz, float old)
    {
        float s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), v = 0.36f * m.SpeedNow; foreach (float e in stackalloc float[] { -1, 1 }) { int i = nextMark; nextMark = (i + 1) % Marks; mx[i] = px + 0.4f * m.R * s + e * 0.55f * m.R * c; mz[i] = pz + 0.4f * m.R * c - e * 0.55f * m.R * s; ox[i] = e * c * v; oz[i] = -e * s * v; age[i] = old; mr[i] = m.R; mk[i] = pace; }
    }
    public void Arms(float dt)
    {
        Array.Clear(arm); for (int i = 0; i < Marks; i++)
        {
            if (mk[i] <= 0) continue; age[i] += dt; float life = 3f + 2.2f * MathF.Sqrt(mr[i]), k = mk[i] * 0.70f * (0.55f + 0.45f * MathF.Sin(i * 2.4f) * MathF.Sin(i * 0.37f)) /* never one unbroken line */ * (1 - age[i] / life); if (k <= 0.03f) { mk[i] = 0; continue; } blank = false;
            float x = mx[i] + ox[i] * age[i], z = mz[i] + oz[i] * age[i], r = MathF.Max(1.6f * Cell, mr[i] * (0.2f + 0.1f * age[i] / life)); int n = (int)MathF.Ceiling(r / Cell), ix = Mathf.RoundToInt(x / Cell), iz = Mathf.RoundToInt(z / Cell); if (Math.Abs(ix - cx) > S / 2 - n - 2 || Math.Abs(iz - cz) > S / 2 - n - 2) continue;
            for (int b = -n; b <= n; b++) for (int a = -n; a <= n; a++) { float dx = (ix + a) * Cell - x, dz = (iz + b) * Cell - z, d = MathF.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; int q = W(iz + b) * S + W(ix + a); arm[q] = MathF.Max(arm[q], k * (1 - d * d)); }
        }
    }
    public void Patch(float x, float z, float r, float k)
    {
        if (side == 0) return; int n = (int)MathF.Ceiling(r / Cell), ix = Mathf.RoundToInt(x / Cell), iz = Mathf.RoundToInt(z / Cell); if (n > S / 4 || Math.Abs(ix - cx) > S / 2 - n - 2 || Math.Abs(iz - cz) > S / 2 - n - 2) return;
        for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++) { float dx = (ix + i) * Cell - x, dz = (iz + j) * Cell - z, d = MathF.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; int q = W(iz + j) * S + W(ix + i); f[q] = MathF.Max(f[q], k * MathF.Min(1, 1.7f * (1 - d))); }
        blank = false;
    }
    /// <summary>A band of foam from one place to the other, broken here and there: the waterline of something long.</summary>
    public void Band(float x0, float z0, float x1, float z1, float r0, float r1, float k, float time)
    {
        if (side == 0) return; float d = MathF.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); int n = Math.Clamp((int)(d / MathF.Max(0.6f * Cell, 0.35f * MathF.Min(r0, r1))), 1, 64); for (int i = 0; i <= n; i++) { float t = i / (float)n, x = Num.Lerp(x0, x1, t), z = Num.Lerp(z0, z1, t), u = 9 * t + 0.7f * time, v = 0.5f + 0.3f * MathF.Sin(u * 1.7f + x0) + 0.2f * MathF.Sin(u * 4.1f); Patch(x, z, MathF.Max(1.7f * Cell, Num.Lerp(r0, r1, t) * (0.6f + 0.7f * v)), k * (0.55f + 0.45f * v)); }
    }
    /* What stirs the surface is what cuts it: each hand, each foot and the end of the tail, where the drawn body has them */
    readonly System.Collections.Generic.Dictionary<int, Vector3[]> cuts = new(); float tick; uint dice = 1; float U() { dice = dice * 1664525 + 1013904223; return (dice >> 8) / 16777216f; }
    void Strokes(Monster m, float pace)
    {
        Core.Body.Mover mv = null; foreach (var v in KaijuView.Live) if (v.Of == m && v.Visible) mv = v.Mover; if (mv == null || mv.Swim < 0.3f || mv.Sea == null || tick <= 0) return; if (!cuts.TryGetValue(m.Id, out var was)) cuts[m.Id] = was = new Vector3[5]; float r = m.R, s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), sq = MathF.Sqrt(9.81f * r), fine = Num.Lerp(1, 0.4f, Num.Smooth(6, 40, r)) /* round a giant one sees spray, not single drops */; var P = mv.Pose.P; var tail = mv.Rig.Tail;
        for (int i = 0; i < 5; i++)
        {
            if (i == 4 && tail.Length == 0) break; if (i < 4 && !mv.Rig.Limbs[i].Fore && m.Species == Species.Ferrox) { Wash(mv, i, r, s, c, pace); continue; } var w = mv.ToWorld(i < 4 ? P[mv.Rig.Limbs[i].End] : P[tail[^1]]); var at = new Vector3(w.X, w.Y, w.Z); var go = (at - was[i]) / tick; bool jumped = (at - was[i]).LengthSquared() > 4 * r * r; float before = was[i].Y; was[i] = at; if (jumped || m.Species == Species.Ferrox) continue;
            float level = mv.Sea(at.X, at.Z), h = (at.Y - level) / r, wet = 1 - Num.Smooth(0.10f, 0.42f, MathF.Abs(h)), hard = Num.Clamp01(go.Length() / (1.3f * sq)); if (wet <= 0 || hard < 0.12f) continue; float size = i == 4 ? 0.42f : 0.34f; Patch(at.X, at.Z, MathF.Max(1.6f * Cell, size * r * (0.7f + 0.5f * U())), wet * MathF.Min(0.9f, 0.35f + 0.8f * hard));
            if (i < 4 && before > level && at.Y <= level && hard > 0.3f) Splashes.Now?.Burst(at.X + 0.1f * r * s, at.Z + 0.1f * r * c, (mv.Rig.Limbs[i].Fore ? 0.24f : 0.18f) * r, 0.6f + 0.7f * hard, 0.6f * m.Vx, 0.6f * m.Vz);   // a hand strikes the water
            // it goes in or comes out: water is thrown the way it moves
            if (LipSpray.Now is { } spray && (before - level) * (at.Y - level) < 0 && hard > 0.2f) { float g = Num.Lerp(9.8f, 0.85f * Growth.Gravity(r), Num.Smooth(3, 15, r)), up = MathF.Sqrt(2 * g * r) * (0.35f + 0.45f * hard); for (int n = (int)(8 + 16 * hard); n > 0; n--) { float a = U() * MathF.Tau, o = 0.3f * up * U(); spray.Fall(new Vector3(at.X, level + 0.04f * r, at.Z) + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.2f * r, new Vector3(0.35f * go.X + MathF.Cos(a) * o, up * (0.35f + 0.65f * U()), 0.35f * go.Z + MathF.Sin(a) * o), (0.03f + 0.05f * U()) * fine * r, MathF.Min(2.2f, 2.2f * up / g), g); } }
        }
        if (r > 6 && pace > 0.3f && U() < tick * 2.2f / MathF.Pow(r / 6, 0.3f)) { float e = U() < 0.5f ? -1 : 1; Splashes.Now?.Burst(m.X + (0.95f * s + 0.6f * e * c) * r, m.Z + (0.95f * c - 0.6f * e * s) * r, (0.20f + 0.14f * U()) * r, 0.35f + 0.45f * pace, 0.9f * m.Vx, 0.9f * m.Vz); }   // the breast of a big one throws the water aside
        if (LipSpray.Now is { } bow && pace > 0.35f && U() < 26 * tick) { float g = Num.Lerp(9.8f, 0.85f * Growth.Gravity(r), Num.Smooth(3, 15, r)), e = U() < 0.5f ? -1 : 1, up = MathF.Sqrt(g * r) * (0.25f + 0.55f * U()) * pace, x = m.X + (1.0f * s + 0.55f * e * c) * r, z = m.Z + (1.0f * c - 0.55f * e * s) * r; bow.Fall(new Vector3(x, mv.Sea(x, z) + 0.15f * r, z), new Vector3(s, 0, c) * 0.8f * m.SpeedNow + new Vector3(e * c, 0, -e * s) * 0.5f * up + Vector3.Up * up, (0.03f + 0.05f * U()) * fine * r, MathF.Min(2.2f, 2.2f * up / g), g); }
    }
    /// <summary>FERROX: two straight lanes of white water behind its screws, broader the farther they are left behind.</summary>
    void Wash(Core.Body.Mover mv, int limb, float r, float s, float c, float pace) { var w = mv.ToWorld(mv.Pose.P[mv.Rig.Limbs[limb].End]); for (int k = 0; k < 3; k++) { float back = (0.25f + 0.45f * k) * r, off = (U() - 0.5f) * 0.22f * r; Patch(w.X - s * back + c * off, w.Z - c * back - s * off, MathF.Max(1.6f * Cell, (0.24f + 0.07f * k) * r), MathF.Min(0.74f, 0.35f + 0.45f * pace)); } }
    public void Body(Monster m)
    {
        if (m.Species == Species.Ferrox && !m.Air && tick > 0) foreach (var v in KaijuView.Live) if (v.Of == m && v.Visible && v.Mover is { Treads: > 0.15f } up) for (int k = Math.Min(24, (int)(150 * tick + U())); k > 0; k--) { float a = U() * MathF.Tau, o = (0.35f + 0.95f * U()) * m.R; Patch(m.X + MathF.Cos(a) * o, m.Z + MathF.Sin(a) * o, MathF.Max(1.6f * Cell, (0.26f + 0.22f * U()) * m.R), 0.95f * up.Treads); }   // his screws under him hold him up: the water boils round him
        if (m.Air || m.Depth < 0.15f * m.R) return; float pace = Num.Smooth(0.03f, 0.45f, m.SpeedNow / MathF.Sqrt(9.81f * m.R)) * Num.Clamp01(m.Depth / m.R); if (pace < 0.02f) return; Drop(m, pace);
        Strokes(m, pace);
        float x = m.X - MathF.Sin(m.Yaw) * 0.9f * m.R, z = m.Z - MathF.Cos(m.Yaw) * 0.9f * m.R, r = 0.62f * m.R; int n = (int)MathF.Ceiling(r / Cell), ix = Mathf.RoundToInt(x / Cell), iz = Mathf.RoundToInt(z / Cell);
        if (Math.Abs(ix - cx) > S / 2 - n - 2 || Math.Abs(iz - cz) > S / 2 - n - 2) return;
        for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++) { float dx = (ix + i) * Cell - x, dz = (iz + j) * Cell - z, d = MathF.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; int q = W(iz + j) * S + W(ix + i); f[q] = MathF.Max(f[q], 0.85f * pace * (1 - d * d)); blank = false; }
    }
    public void End(ShaderMaterial mat) { for (int i = 0; i < f.Length; i++) { b[2 * i] = (byte)(f[i] * 255); b[2 * i + 1] = (byte)(arm[i] * 255); } if (!blank || !done) { img.SetData(S, S, false, Image.Format.Rg8, b); tex.Update(img); done = blank; } mat.SetShaderParameter(Names.Of("wake_at"), At); }
    bool done;
}
