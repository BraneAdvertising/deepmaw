using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the small boats before the beach (core/Street/Beach.cs): a sailing dinghy and a motor boat, own shapes, painted by shaders/street/thing.gdshader. They lie on the waves.</summary>
public partial class BoatsView : Node3D
{
    readonly World w; readonly Crowd c; readonly Herd[] herds = new Herd[2];
    public BoatsView() { }
    public BoatsView(World world) { w = world; c = w.Crowd; }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>A hull from bow (+z) to stern: at each place half its width at the rim and at the keel line, and how high the rim stands.</summary>
    static void Hull(CarShapes.Skin s, (float Z, float Rim, float Low, float High, float Keel)[] a, float side, float deck)
    {
        for (int i = 0; i + 1 < a.Length; i++) foreach (int e in new[] { 1, -1 })
            {
                var p = a[i]; var q = a[i + 1]; Vector3 A = V(e * p.Rim, p.High, p.Z), B = V(e * q.Rim, q.High, q.Z), C = V(e * q.Low, q.Keel, q.Z), D = V(e * p.Low, p.Keel, p.Z), K = V(0, p.Keel - 0.12f, p.Z), L = V(0, q.Keel - 0.12f, q.Z); Vector3 a1 = V(e * p.Rim * .86f, p.High - .02f, p.Z), b1 = V(e * q.Rim * .86f, q.High - .02f, q.Z), c1 = V(e * q.Low * .7f, .12f, q.Z), d1 = V(e * p.Low * .7f, .12f, p.Z);
                void F(Vector3 m, Vector3 n, Vector3 o, Vector3 r, float part) { if (e > 0) s.Quad(m, n, o, r, part); else s.Quad(r, o, n, m, part); }
                F(A, D, C, B, side); F(D, K, L, C, side); F(A, B, b1, a1, deck); F(a1, b1, c1, d1, deck); F(d1, c1, V(0, .12f, q.Z), V(0, .12f, p.Z), 2);
            }
        var t = a[^1]; s.Quad(V(t.Rim, t.High, t.Z), V(t.Low, t.Keel, t.Z), V(-t.Low, t.Keel, t.Z), V(-t.Rim, t.High, t.Z), side);
    }
    static ArrayMesh Shape(int sail, Material mat)
    {
        var s = new CarShapes.Skin(); if (sail == 1)
        {
            Hull(s, new[] { (2.9f, .03f, .02f, .78f, .1f), (2.2f, .46f, .2f, .68f, -.1f), (1f, .88f, .5f, .58f, -.2f), (-.6f, 1f, .62f, .52f, -.2f), (-2.3f, .82f, .55f, .55f, -.1f) }, 5, 2);
            s.Box(V(0, 3.1f, .75f), V(.04f, 2.9f, .04f), 14); s.Box(V(0, 1.05f, -.65f), V(.03f, .03f, 1.4f), 14); foreach (int e in new[] { 1, -1 }) { Vector3 A = V(.02f * e, 5.9f, .7f), B = V(.02f * e, 1.12f, .7f), C = V(.02f * e + .25f, 1.12f, -2f), M = V(.02f * e + .2f, 3.4f, -.75f); if (e > 0) { s.Quad(A, M, B, B, 5); s.Quad(M, C, B, B, 5); } else { s.Quad(B, B, M, A, 5); s.Quad(B, B, C, M, 5); } Vector3 P = V(.02f * e, 5f, .8f), Q = V(.02f * e, .85f, 2.75f), R = V(.02f * e + .22f, 1f, .85f); if (e > 0) s.Quad(P, R, Q, Q, 15); else s.Quad(Q, Q, R, P, 15); }
            s.Box(V(0, .5f, -.4f), V(.75f, .03f, .14f), 2); s.Box(V(0, .3f, -2.42f), V(.03f, .45f, .12f), 2);
        }
        else
        {
            Hull(s, new[] { (2.6f, .04f, .02f, .92f, .15f), (1.9f, .6f, .25f, .85f, -.1f), (.6f, 1f, .65f, .75f, -.2f), (-2.3f, .98f, .75f, .68f, -.15f) }, 15, 5);
            s.Box(V(0, .85f, .75f), V(.62f, .2f, .5f), 5); foreach (int e in new[] { 1, -1 }) if (e > 0) s.Quad(V(-.62f, 1.05f, 1.1f), V(.62f, 1.05f, 1.1f), V(.55f, 1.5f, .72f), V(-.55f, 1.5f, .72f), 6); else s.Quad(V(-.55f, 1.5f, .71f), V(.55f, 1.5f, .71f), V(.62f, 1.05f, 1.09f), V(-.62f, 1.05f, 1.09f), 6); s.Box(V(0, .45f, -.6f), V(.7f, .06f, .22f), 2); s.Box(V(0, .75f, -2.5f), V(.2f, .32f, .18f), 0);
        }
        return s.Finish(mat, Vector2.Zero);
    }
    public override void _Ready()
    {
        var box = new Aabb(new(-4000, -10, -4000), new(8000, 60, 8000)); var mat = Surfaces.Mat("street/thing", ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png"))); for (int k = 0; k < 2; k++) herds[k] = new Herd(this, k == 1 ? "Dinghies" : "MotorBoats", box, Math.Max(1, c.Bx.Length), 3.2f, new Mesh[] { Shape(k, mat) }, new[] { 2.5f }, new[] { Math.Max(1, c.Bx.Length) }, c.Bx.Length + 1) { ShadowFrom = 30 };
    }
    /// <summary>With --checkmay: boats left out, and those of them that would have been drawn after all.</summary>
    public static long Left, Lost;
    public void Draw(Camera3D cam, float shadow, float blend)
    {
        foreach (var h in herds) h.Begin(cam, 1, shadow); float back = (1 - blend) * World.Dt; for (int b = 0; b < c.Bx.Length; b++)
        {
            if (!w.Food.Alive[c.BoatFood[b]]) continue; float s = MathF.Sin(c.Byaw[b]), n = MathF.Cos(c.Byaw[b]), x = c.Bx[b] - s * c.Bv[b] * back, z = c.Bz[b] - n * c.Bv[b] * back; bool out_ = !herds[c.Sails[b]].May(x, 0, z, 1, 6 /* waves */); if (out_ && !Herd.Check) continue; float H(float along, float side) => w.Sea.Height(x + s * along + n * side, z + n * along - s * side, w.Time); float bow = H(2, 0), stern = H(-2, 0), port = H(0, .9f), star = H(0, -.9f); var h = herds[c.Sails[b]];
            var t = new Basis(Vector3.Up, c.Byaw[b]) * new Basis(Vector3.Right, -MathF.Atan2(bow - stern, 4) - .02f * c.Bv[b]) * new Basis(Vector3.Back, MathF.Atan2(port - star, 1.8f) + (c.Sails[b] == 1 ? .04f * c.Bv[b] : 0)); var a = h.One; a[0] = t.X.X; a[1] = t.Y.X; a[2] = t.Z.X; a[3] = x; a[4] = t.X.Y; a[5] = t.Y.Y; a[6] = t.Z.Y; a[7] = (bow + stern) / 2; a[8] = t.X.Z; a[9] = t.Y.Z; a[10] = t.Z.Z; a[11] = z; a[12] = b * .618f % 1; a[13] = a[14] = a[15] = 0; h.Put(b, 1); if (out_) { Left++; if (h.Has(b)) Lost++; }
        }
        foreach (var h in herds) h.End();
    }
}
