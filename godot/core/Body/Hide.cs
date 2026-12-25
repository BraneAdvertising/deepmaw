using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>The outside of a model as a few hundred points with the way they face, each moved by its two strongest bones: enough to know where jaws and hands meet the skin and how deep one body stands in another.
/// Made from the models (kaiju/*.glb) by `dotnet run --project godot/test -- hides`, which writes Hide.Data.cs.</summary>
public sealed partial class Hide
{
    public readonly int Count; public readonly Vector3[] At, Out; public readonly byte[] Bone, Second; public readonly float[] Share;
    Hide(string packed)
    {
        var b = Convert.FromBase64String(packed); Count = (b.Length - 4) / 12; At = new Vector3[Count]; Out = new Vector3[Count]; Bone = new byte[Count]; Second = new byte[Count]; Share = new float[Count];
        for (int i = 0; i < Count; i++) { int k = 4 + 12 * i; float S(int o) => BitConverter.ToInt16(b, k + o) / 4096f; At[i] = new(S(0), S(2), S(4)); Out[i] = Vector3.Normalize(new((sbyte)b[k + 6], (sbyte)b[k + 7], (sbyte)b[k + 8])); Bone[i] = b[k + 9]; Second[i] = b[k + 10]; Share[i] = b[k + 11] / 255f; }
    }
    public static string Pack(Rig rig, Vector3[] at, Vector3[] way, int[] bone, int[] second, float[] share)
    {
        var order = Order(rig); var b = new byte[4 + 12 * at.Length]; BitConverter.TryWriteBytes(b, Key(rig)); for (int i = 0; i < at.Length; i++) { int k = 4 + 12 * i; void S(int o, float v) => BitConverter.TryWriteBytes(b.AsSpan(k + o), (short)Math.Clamp(MathF.Round(v * 4096), -32768, 32767)); S(0, at[i].X); S(2, at[i].Y); S(4, at[i].Z); b[k + 6] = (byte)(sbyte)MathF.Round(way[i].X * 127); b[k + 7] = (byte)(sbyte)MathF.Round(way[i].Y * 127); b[k + 8] = (byte)(sbyte)MathF.Round(way[i].Z * 127); b[k + 9] = (byte)Array.IndexOf(order, bone[i]); b[k + 10] = (byte)Array.IndexOf(order, second[i]); b[k + 11] = (byte)MathF.Round(share[i] * 255); } return Convert.ToBase64String(b);
    }
    static float Key(Rig rig) { float s = rig.Names.Length; foreach (var p in rig.At) s += 1.7f * p.X * p.X + p.Y + 0.37f * p.Z; return s; }
    /// <summary>The bones by name. The engine hands out the bones of a model in another order than its file has them: the data knows them by their place in this one.</summary>
    static int[] Order(Rig rig) { var o = new int[rig.Names.Length]; for (int i = 0; i < o.Length; i++) o[i] = i; Array.Sort(o, (a, b) => string.CompareOrdinal(rig.Names[a], rig.Names[b])); return o; }
    Hide(Hide h, Rig rig) { var o = Order(rig); (Count, At, Out, Share) = (h.Count, h.At, h.Out, h.Share); Bone = new byte[Count]; Second = new byte[Count]; for (int i = 0; i < Count; i++) { Bone[i] = (byte)o[h.Bone[i]]; Second[i] = (byte)o[h.Second[i]]; } }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Rig, Hide> fits = new();
    static Hide[] all; static float[] keys;
    /// <summary>That of the form whose bones these are; null for bones it does not know.</summary>
    public static Hide Of(Rig rig)
    {
        if (fits.TryGetValue(rig, out var fit)) return fit; if (all == null) { keys = Array.ConvertAll(Data, s => BitConverter.ToSingle(Convert.FromBase64String(s[..8]), 0)); var a = new Hide[Data.Length]; for (int i = 0; i < a.Length; i++) a[i] = new Hide(Data[i]); all = a; } float key = Key(rig), best = 0.02f; Hide found = null; for (int i = 0; i < Data.Length; i++) { float d = MathF.Abs(keys[i] - key); if (d < best) { best = d; found = all[i]; } } return found == null ? null : fits.GetValue(rig, x => new Hide(found, x));
    }
}
